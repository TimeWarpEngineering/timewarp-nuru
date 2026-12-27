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
// - A constructor argument prefers `ConstructorParametersEquatableArray` (optional defaults) and falls back to
//   `ConstructorDependencyTypesEquatableArray`; an optional parameter with a default uses it when nothing resolves.
// - The default options section key is the class name minus a trailing `Options`.
// - An options value local is `__name` for a constructor dependency and `__nameValue` for a delegate
//   parameter; a keyword parameter arrives as `@type`, so the suffix goes on the identifier, not the token.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ServiceResolverEmitter
{
  public static void Emit(StringBuilder stringBuilder, HandlerDefinition handlerDefinition, ImmutableArray<ServiceDefinition> services, int indent = 6, bool useRuntimeDI = false, string runtimeDISuffix = "", string? loggerFactoryFieldName = null, ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default)
  {
    string indentStr = new(' ', indent);

    foreach (ParameterBinding parameterBinding in handlerDefinition.ServiceParameters)
    {
      EmitServiceResolution(stringBuilder, parameterBinding, services, httpClientConfigurations, loggerFactoryFieldName, indentStr, useRuntimeDI, runtimeDISuffix);
    }
  }

  private static void EmitServiceResolution(StringBuilder stringBuilder, ParameterBinding parameterBinding, ImmutableArray<ServiceDefinition> services, ImmutableArray<HttpClientConfiguration> httpClientConfigurations, string? loggerFactoryFieldName, string indent, bool useRuntimeDI, string runtimeDISuffix)
  {
    string typeName = parameterBinding.ParameterTypeName;
    string varName = CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName);

    if (IsConfigurationType(typeName))
    {
      if (CSharpIdentifierUtils.Bare(varName) != "configuration")
        stringBuilder.AppendLine($"{indent}{typeName} {varName} = configuration;");

      return;
    }

    if (IsTerminalType(typeName))
    {
      stringBuilder.AppendLine(
        $"{indent}{typeName} {varName} = __fw_ITerminal;");
      return;
    }

    if (IsNuruAppType(typeName))
    {
      stringBuilder.AppendLine(
        $"{indent}{typeName} {varName} = __fw_NuruApp;");
      return;
    }

    if (TryGetOptionsInnerType(typeName, out string? innerTypeName))
    {
      string configurationKey = parameterBinding.SourceName != typeName ? parameterBinding.SourceName : GetConfigurationSectionKey(innerTypeName!);
      EmitOptionsBinding(stringBuilder, typeName, innerTypeName!, varName, configurationKey, parameterBinding.ValidatorTypeName, indent);
      return;
    }

    string expression = ResolveServiceExpression(typeName, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);
    stringBuilder.AppendLine(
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
      ServiceDefinition? runtimeServiceDefinition = FindService(typeName, services);
      string providerMethod = runtimeServiceDefinition?.ServiceLifetime == ServiceLifetime.SessionScoped
        ? $"GetServiceProvider{runtimeDISuffix}"
        : $"GetResolutionProvider{runtimeDISuffix}";
      return $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<{typeName}>({providerMethod}(app))";
    }

    if (FrameworkServices.IsMediatorServiceType(typeName))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? serviceDefinition = FindService(typeName, services);
    if (serviceDefinition is not null)
    {
      return serviceDefinition.ServiceLifetime == ServiceLifetime.Transient
        ? ServiceScopeExpressions.Construct(serviceDefinition, services, ServiceResolveMode.Command)
        : ServiceScopeExpressions.Read(serviceDefinition, services, ServiceResolveMode.Command);
    }

    if (!httpClientConfigurations.IsDefaultOrEmpty)
    {
      string normalizedTypeName = NormalizeTypeName(typeName);
      HttpClientConfiguration? httpClientConfiguration = httpClientConfigurations.FirstOrDefault(eachHttpClientConfiguration =>
        eachHttpClientConfiguration.ServiceTypeName is not null && NormalizeTypeName(eachHttpClientConfiguration.ServiceTypeName) == normalizedTypeName);

      if (httpClientConfiguration?.ImplementationTypeName is not null)
      {
        string httpClientField = InterceptorEmitter.GetHttpClientFieldName(httpClientConfiguration.ServiceTypeName!);
        return $"new {httpClientConfiguration.ImplementationTypeName}({httpClientField})";
      }
    }

    return $"default! /* ERROR: Service {typeName} not registered */";
  }

  private static ServiceDefinition? FindService(string typeName, ImmutableArray<ServiceDefinition> services)
  {
    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (serviceDefinition.IsInternalType)
        continue;
      if (serviceDefinition.ServiceTypeName == typeName)
        return serviceDefinition;
    }

    string normalizedTypeName = NormalizeTypeName(typeName);
    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (serviceDefinition.IsInternalType)
        continue;
      if (NormalizeTypeName(serviceDefinition.ServiceTypeName) == normalizedTypeName)
        return serviceDefinition;
    }

    return null;
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal)
      ? typeName[8..]
      : typeName;
  }

  internal static bool IsConfigurationType(string typeName)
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
    ParameterBinding parameterBinding,
    out string innerTypeName,
    out string sectionKey)
  {
    innerTypeName = "";
    sectionKey = "";
    if (!TryGetOptionsInnerType(parameterBinding.ParameterTypeName, out string? inner) || inner is null)
      return false;

    innerTypeName = inner;
    sectionKey = parameterBinding.SourceName != parameterBinding.ParameterTypeName
      ? parameterBinding.SourceName
      : GetConfigurationSectionKey(inner);
    return true;
  }

  internal static bool TryEmitConstructorOptions(StringBuilder stringBuilder, ParameterBinding parameterBinding, string indent)
  {
    if (!TryDescribeBoundOptions(parameterBinding, out string innerTypeName, out string sectionKey))
      return false;

    EmitOptionsBinding(
      stringBuilder,
      parameterBinding.ParameterTypeName,
      innerTypeName,
      $"__{parameterBinding.ParameterName}",
      sectionKey,
      parameterBinding.ValidatorTypeName,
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
    StringBuilder stringBuilder,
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

    stringBuilder.AppendLine($"{indent}// Resolve {optionsTypeName} from configuration section \"{sectionKey}\"");
    stringBuilder.AppendLine($"{indent}{innerTypeName} {valueVarName} = {configurationExpression}.GetSection(\"{sectionKey}\").Get<{innerTypeName}>() ?? new();");

    if (validatorTypeName is not null)
    {
      string validatorVarName = $"__{compoundName}Validator";
      string resultVarName = $"__{compoundName}ValidationResult";

      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"{indent}// Validate options using {validatorTypeName}");
      stringBuilder.AppendLine($"{indent}var {validatorVarName} = new {validatorTypeName}();");
      stringBuilder.AppendLine($"{indent}global::Microsoft.Extensions.Options.ValidateOptionsResult {resultVarName} = {validatorVarName}.Validate(null, {valueVarName});");
      stringBuilder.AppendLine($"{indent}if ({resultVarName}.Failed)");
      stringBuilder.AppendLine($"{indent}{{");
      stringBuilder.AppendLine($"{indent}  throw new global::Microsoft.Extensions.Options.OptionsValidationException(");
      stringBuilder.AppendLine($"{indent}    \"{GetShortTypeName(innerTypeName)}\",");
      stringBuilder.AppendLine($"{indent}    typeof({innerTypeName}),");
      stringBuilder.AppendLine($"{indent}    {resultVarName}.Failures ?? [{resultVarName}.FailureMessage ?? \"Validation failed\"]);");
      stringBuilder.AppendLine($"{indent}}}");
      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine($"{indent}{optionsTypeName} {varName} = global::Microsoft.Extensions.Options.Options.Create({valueVarName});");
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
    ServiceDefinition serviceDefinition,
    ImmutableArray<ServiceDefinition> services,
    ServiceResolveMode serviceResolveMode = ServiceResolveMode.Command
  )
  {
    if (!serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty && serviceDefinition.ConstructorParametersEquatableArray.Length > 0)
    {
      return string.Join(", ", serviceDefinition.ConstructorParametersEquatableArray
        .Select(constructorParameter => ResolveParameterExpression(constructorParameter, services, serviceResolveMode)));
    }

    if (serviceDefinition.ConstructorDependencyTypesEquatableArray.IsDefaultOrEmpty)
      return "";

    return string.Join(", ", serviceDefinition.ConstructorDependencyTypesEquatableArray.Select(dep => ResolveDepExpression(dep, services, serviceResolveMode)));
  }

  private static string ResolveParameterExpression(ConstructorParameter constructorParameter, ImmutableArray<ServiceDefinition> services, ServiceResolveMode serviceResolveMode)
  {
    if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
    {
      return FrameworkServices.GetFieldName(constructorParameter.TypeName);
    }

    if (FrameworkServices.IsMediatorServiceType(constructorParameter.TypeName))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? dependencyServiceDefinition = FindService(constructorParameter.TypeName, services);
    if (dependencyServiceDefinition is not null)
    {
      if (dependencyServiceDefinition.ServiceLifetime == ServiceLifetime.Transient)
        return ServiceScopeExpressions.Construct(dependencyServiceDefinition, services, serviceResolveMode);

      return ServiceScopeExpressions.Read(dependencyServiceDefinition, services, serviceResolveMode);
    }

    if (constructorParameter.HasDefaultValue && constructorParameter.DefaultValue is not null)
    {
      return constructorParameter.DefaultValue;
    }

    return $"default! /* ERROR: Cannot resolve {constructorParameter.TypeName} */";
  }

  private static string ResolveDepExpression(string depType, ImmutableArray<ServiceDefinition> services, ServiceResolveMode serviceResolveMode)
  {
    if (FrameworkServices.IsFrameworkServiceType(depType))
    {
      return FrameworkServices.GetFieldName(depType);
    }

    if (FrameworkServices.IsMediatorServiceType(depType))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? dependencyServiceDefinition = FindService(depType, services);
    if (dependencyServiceDefinition is not null)
    {
      if (dependencyServiceDefinition.ServiceLifetime == ServiceLifetime.Transient)
        return ServiceScopeExpressions.Construct(dependencyServiceDefinition, services, serviceResolveMode);

      return ServiceScopeExpressions.Read(dependencyServiceDefinition, services, serviceResolveMode);
    }

    return $"default! /* ERROR: Cannot resolve {depType} */";
  }
}
