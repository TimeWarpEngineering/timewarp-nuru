#region Purpose
// Emits service resolution code for handler parameters.
// Generates instantiation code for registered services (static DI).
// Supports constructor parameters with optional default values.
#endregion
#region Design
// IOptions<T> is not a container service under source-generated DI. Delegate parameters and
// endpoint Handler constructors share EmitOptionsBinding: section key from the binding
// (or the type name minus a trailing Options), then Options.Create. A found IValidateOptions<T>
// runs before the value is wrapped. The configuration expression is the route's configuration
// local, or an IConfiguration resolved from a service provider inside the source-gen mediator
// container. IOptionsSnapshot<T> and IOptionsMonitor<T> are not this path.
// - IConfiguration and IConfigurationRoot use the local `configuration` variable built by
//   ConfigurationEmitter; a parameter already named `configuration` is not redeclared (CS0136/CS0165).
// - `NuruApp` and ITerminal resolve to framework service fields, so handlers can invoke other routes through
//   `app.RunAsync`.
// - ILogger<T>, ILogger and ILoggerFactory come from the app's logger factory, also under runtime DI.
// - Under runtime DI the command scope is used when active; session-scoped services stay on the root provider
//   so a command scope does not dispose them.
// - ISender, IPublisher and IMediator resolve to the generated mediator under source-gen DI.
// - An unregistered service emits `default! /* ERROR ... */`; source-gen DI reports it (NURU050 for handler
//   services, NURU051 for constructor dependencies).
// - A constructor argument prefers `ConstructorParameters` (optional defaults) and falls back to
//   `ConstructorDependencyTypes`; an optional parameter with a default uses it when nothing resolves.
// - The default options section key is the class name minus a trailing `Options`.
// - An options value local is `__name` for a constructor dependency and `__nameValue` for a delegate
//   parameter; a keyword parameter arrives as `@type`, so the suffix goes on the identifier, not the token.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ServiceResolverEmitter
{
  public static void Emit(StringBuilder sb, HandlerDefinition handler, ImmutableArray<ServiceDefinition> services, int indent = 6, bool useRuntimeDI = false, string runtimeDISuffix = "", string? loggerFactoryFieldName = null, ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default)
  {
    string indentStr = new(' ', indent);

    foreach (ParameterBinding param in handler.ServiceParameters)
    {
      EmitServiceResolution(sb, param, services, httpClientConfigurations, loggerFactoryFieldName, indentStr, useRuntimeDI, runtimeDISuffix);
    }
  }

  private static void EmitServiceResolution(StringBuilder sb, ParameterBinding param, ImmutableArray<ServiceDefinition> services, ImmutableArray<HttpClientConfiguration> httpClientConfigurations, string? loggerFactoryFieldName, string indent, bool useRuntimeDI, string runtimeDISuffix)
  {
    string typeName = param.ParameterTypeName;
    string varName = CSharpIdentifierUtils.EscapeIfKeyword(param.ParameterName);

    if (IsConfigurationType(typeName))
    {
      if (CSharpIdentifierUtils.Bare(varName) != "configuration")
        sb.AppendLine($"{indent}{typeName} {varName} = configuration;");

      return;
    }

    if (IsTerminalType(typeName))
    {
      sb.AppendLine(
        $"{indent}{typeName} {varName} = __fw_ITerminal;");
      return;
    }

    if (IsNuruAppType(typeName))
    {
      sb.AppendLine(
        $"{indent}{typeName} {varName} = __fw_NuruApp;");
      return;
    }

    if (TryGetOptionsInnerType(typeName, out string? innerTypeName))
    {
      string configurationKey = param.SourceName != typeName ? param.SourceName : GetConfigurationSectionKey(innerTypeName!);
      EmitOptionsBinding(sb, typeName, innerTypeName!, varName, configurationKey, param.ValidatorTypeName, indent);
      return;
    }

    string expression = ResolveServiceExpression(typeName, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);
    sb.AppendLine(
      $"{indent}{typeName} {varName} = {expression};");
  }

  internal static string ResolveServiceExpression
  (
    string typeName,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations,
    string? loggerFactoryFieldName,
    bool useRuntimeDI,
    string runtimeDISuffix
  )
  {
    if (LoggerExpressions.IsLoggingServiceType(typeName))
      return LoggerExpressions.Resolve(typeName, loggerFactoryFieldName);

    if (useRuntimeDI)
    {
      ServiceDefinition? runtimeService = FindService(typeName, services);
      string providerMethod = runtimeService?.Lifetime == ServiceLifetime.SessionScoped
        ? $"GetServiceProvider{runtimeDISuffix}"
        : $"GetResolutionProvider{runtimeDISuffix}";
      return $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<{typeName}>({providerMethod}(app))";
    }

    if (FrameworkServices.IsMediatorServiceType(typeName))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? service = FindService(typeName, services);
    if (service is not null)
    {
      return service.Lifetime == ServiceLifetime.Transient
        ? ServiceScopeExpressions.Construct(service, services, ServiceResolveMode.Command)
        : ServiceScopeExpressions.Read(service, services, ServiceResolveMode.Command);
    }

    if (!httpClientConfigurations.IsDefaultOrEmpty)
    {
      string normalizedTypeName = NormalizeTypeName(typeName);
      HttpClientConfiguration? httpClientConfig = httpClientConfigurations.FirstOrDefault(c =>
        c.ServiceTypeName is not null && NormalizeTypeName(c.ServiceTypeName) == normalizedTypeName);

      if (httpClientConfig?.ImplementationTypeName is not null)
      {
        string httpClientField = InterceptorEmitter.GetHttpClientFieldName(httpClientConfig.ServiceTypeName!);
        return $"new {httpClientConfig.ImplementationTypeName}({httpClientField})";
      }
    }

    return $"default! /* ERROR: Service {typeName} not registered */";
  }

  private static ServiceDefinition? FindService(string typeName, ImmutableArray<ServiceDefinition> services)
  {
    foreach (ServiceDefinition service in services)
    {
      if (service.IsInternalType)
        continue;
      if (service.ServiceTypeName == typeName)
        return service;
    }

    string normalizedTypeName = NormalizeTypeName(typeName);
    foreach (ServiceDefinition service in services)
    {
      if (service.IsInternalType)
        continue;
      if (NormalizeTypeName(service.ServiceTypeName) == normalizedTypeName)
        return service;
    }

    return null;
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal)
      ? typeName[8..]
      : typeName;
  }

  private static bool IsConfigurationType(string typeName)
  {
    return typeName is "global::Microsoft.Extensions.Configuration.IConfiguration"
        or "global::Microsoft.Extensions.Configuration.IConfigurationRoot"
        or "Microsoft.Extensions.Configuration.IConfiguration"
        or "Microsoft.Extensions.Configuration.IConfigurationRoot"
        or "IConfiguration"
        or "IConfigurationRoot";
  }

  private static bool IsTerminalType(string typeName)
  {
    return typeName is "global::TimeWarp.Terminal.ITerminal"
        or "TimeWarp.Terminal.ITerminal"
        or "ITerminal";
  }

  private static bool IsNuruAppType(string typeName)
  {
    return typeName is "global::TimeWarp.Nuru.NuruApp"
        or "TimeWarp.Nuru.NuruApp"
        or "NuruApp";
  }

  internal static bool TryDescribeBoundOptions(
    ParameterBinding binding,
    out string innerTypeName,
    out string sectionKey)
  {
    innerTypeName = "";
    sectionKey = "";
    if (!TryGetOptionsInnerType(binding.ParameterTypeName, out string? inner) || inner is null)
      return false;

    innerTypeName = inner;
    sectionKey = binding.SourceName != binding.ParameterTypeName
      ? binding.SourceName
      : GetConfigurationSectionKey(inner);
    return true;
  }

  internal static bool TryEmitConstructorOptions(StringBuilder sb, ParameterBinding binding, string indent)
  {
    if (!TryDescribeBoundOptions(binding, out string innerTypeName, out string sectionKey))
      return false;

    EmitOptionsBinding(
      sb,
      binding.ParameterTypeName,
      innerTypeName,
      $"__{binding.ParameterName}",
      sectionKey,
      binding.ValidatorTypeName,
      indent);
    return true;
  }

  internal static bool TryGetOptionsInnerType(string typeName, out string? innerTypeName)
  {
    innerTypeName = null;

    string[] prefixes =
    [
      "global::Microsoft.Extensions.Options.IOptions<",
      "Microsoft.Extensions.Options.IOptions<",
      "IOptions<"
    ];

    foreach (string prefix in prefixes)
    {
      if (typeName.StartsWith(prefix, StringComparison.Ordinal) && typeName.EndsWith('>', StringComparison.Ordinal))
      {
        innerTypeName = typeName[prefix.Length..^1];
        return true;
      }
    }

    return false;
  }

  internal static void EmitOptionsBinding(
    StringBuilder sb,
    string optionsTypeName,
    string innerTypeName,
    string varName,
    string sectionKey,
    string? validatorTypeName,
    string indent,
    string configurationExpression = "configuration")
  {
    string compoundName = CSharpIdentifierUtils.Bare(varName);
    string valueVarName = compoundName.StartsWith("__", StringComparison.Ordinal)
      ? $"{compoundName}Value"
      : $"__{compoundName}Value";

    sb.AppendLine($"{indent}// Resolve {optionsTypeName} from configuration section \"{sectionKey}\"");
    sb.AppendLine($"{indent}{innerTypeName} {valueVarName} = {configurationExpression}.GetSection(\"{sectionKey}\").Get<{innerTypeName}>() ?? new();");

    if (validatorTypeName is not null)
    {
      string validatorVarName = $"__{compoundName}Validator";
      string resultVarName = $"__{compoundName}ValidationResult";

      sb.AppendLine();
      sb.AppendLine($"{indent}// Validate options using {validatorTypeName}");
      sb.AppendLine($"{indent}var {validatorVarName} = new {validatorTypeName}();");
      sb.AppendLine($"{indent}global::Microsoft.Extensions.Options.ValidateOptionsResult {resultVarName} = {validatorVarName}.Validate(null, {valueVarName});");
      sb.AppendLine($"{indent}if ({resultVarName}.Failed)");
      sb.AppendLine($"{indent}{{");
      sb.AppendLine($"{indent}  throw new global::Microsoft.Extensions.Options.OptionsValidationException(");
      sb.AppendLine($"{indent}    \"{GetShortTypeName(innerTypeName)}\",");
      sb.AppendLine($"{indent}    typeof({innerTypeName}),");
      sb.AppendLine($"{indent}    {resultVarName}.Failures ?? [{resultVarName}.FailureMessage ?? \"Validation failed\"]);");
      sb.AppendLine($"{indent}}}");
      sb.AppendLine();
    }

    sb.AppendLine($"{indent}{optionsTypeName} {varName} = global::Microsoft.Extensions.Options.Options.Create({valueVarName});");
  }

  private static string GetShortTypeName(string fullTypeName)
  {
    string typeName = fullTypeName;

    if (typeName.StartsWith("global::", StringComparison.Ordinal))
      typeName = typeName[8..];

    int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
    if (lastDot >= 0)
      typeName = typeName[(lastDot + 1)..];

    return typeName;
  }

  private static string GetConfigurationSectionKey(string innerTypeName)
  {
    string className = innerTypeName;

    if (className.StartsWith("global::", StringComparison.Ordinal))
      className = className[8..];

    int lastDot = className.LastIndexOf('.', StringComparison.Ordinal);
    if (lastDot >= 0)
      className = className[(lastDot + 1)..];

    const string OptionsSuffix = "Options";
    if (className.EndsWith(OptionsSuffix, StringComparison.Ordinal) && className.Length > OptionsSuffix.Length)
    {
      return className[..^OptionsSuffix.Length];
    }

    return className;
  }

  internal static string ResolveConstructorArguments
  (
    ServiceDefinition service,
    ImmutableArray<ServiceDefinition> services,
    ServiceResolveMode mode = ServiceResolveMode.Command
  )
  {
    if (!service.ConstructorParameters.IsDefaultOrEmpty && service.ConstructorParameters.Length > 0)
    {
      return string.Join(", ", service.ConstructorParameters
        .Select(param => ResolveParameterExpression(param, services, mode)));
    }

    if (service.ConstructorDependencyTypes.IsDefaultOrEmpty)
      return "";

    return string.Join(", ", service.ConstructorDependencyTypes.Select(dep => ResolveDepExpression(dep, services, mode)));
  }

  private static string ResolveParameterExpression(ConstructorParameter param, ImmutableArray<ServiceDefinition> services, ServiceResolveMode mode)
  {
    if (FrameworkServices.IsFrameworkServiceType(param.TypeName))
    {
      return FrameworkServices.GetFieldName(param.TypeName);
    }

    if (FrameworkServices.IsMediatorServiceType(param.TypeName))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? depService = FindService(param.TypeName, services);
    if (depService is not null)
    {
      if (depService.Lifetime == ServiceLifetime.Transient)
        return ServiceScopeExpressions.Construct(depService, services, mode);

      return ServiceScopeExpressions.Read(depService, services, mode);
    }

    if (param.HasDefaultValue && param.DefaultValue is not null)
    {
      return param.DefaultValue;
    }

    return $"default! /* ERROR: Cannot resolve {param.TypeName} */";
  }

  private static string ResolveDepExpression(string depType, ImmutableArray<ServiceDefinition> services, ServiceResolveMode mode)
  {
    if (FrameworkServices.IsFrameworkServiceType(depType))
    {
      return FrameworkServices.GetFieldName(depType);
    }

    if (FrameworkServices.IsMediatorServiceType(depType))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? depService = FindService(depType, services);
    if (depService is not null)
    {
      if (depService.Lifetime == ServiceLifetime.Transient)
        return ServiceScopeExpressions.Construct(depService, services, mode);

      return ServiceScopeExpressions.Read(depService, services, mode);
    }

    return $"default! /* ERROR: Cannot resolve {depType} */";
  }
}
