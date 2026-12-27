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
// - BindingLocal gives each delegate service a __bound_ local, including IConfiguration and
//   IConfigurationRoot parameters that read the route's configuration local.
// - `NuruApp` and ITerminal resolve to framework service fields, so handlers can invoke other routes through
//   `app.RunAsync`.
// - ILogger<T>, ILogger and ILoggerFactory come from the app's logger factory, also under runtime DI.
// - Runtime DI resolves from the active command scope or falls back to the root provider.
// - ISender, IPublisher and IMediator resolve to the generated mediator under source-gen DI.
// - Source-gen DI reports missing registrations before emission (NURU050 for handler
//   services, NURU051 for constructor dependencies).
// - An optional constructor parameter uses its default value when no service resolves.
// - The default options section key is the class name minus a trailing `Options`.
// - Options temporaries have separate prefixes so a binding named optionsValue cannot collide
//   with the value read for a binding named options.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ServiceResolverEmitter
{
  public static void Emit(StringBuilder stringBuilder, HandlerDefinition handlerDefinition, ImmutableArray<ServiceDefinition> services, int indent = 6, bool useRuntimeDI = false, string runtimeDISuffix = "", string? loggerFactoryFieldName = null, ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default)
  {
    string indentStr = new(' ', indent);

    ServiceResolver serviceResolver = new(services, httpClientConfigurations,
      useRuntimeDI ? $"GetResolutionProvider{runtimeDISuffix}(app)" : null, loggerFactoryFieldName);

    foreach (ParameterBinding parameterBinding in handlerDefinition.ServiceParameters)
    {
      string typeName = parameterBinding.ParameterTypeName;
      string varName = CSharpIdentifierUtils.BindingLocal(parameterBinding.ParameterName);
      if (TryDescribeBoundOptions(parameterBinding, out string innerTypeName, out string sectionKey))
      {
        EmitOptionsBinding(stringBuilder, typeName, innerTypeName, varName, sectionKey, parameterBinding.ValidatorTypeName, indentStr);
        continue;
      }

      string expression = serviceResolver.Resolve(typeName, ServiceResolveMode.Command, ServiceSite.Delegate).Emit();
      stringBuilder.AppendLine($"{indentStr}{typeName} {varName} = {expression};");
    }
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
      CSharpIdentifierUtils.ConstructorLocal(parameterBinding.ParameterName),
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
    string valueVarName = $"__optionsValue{varName}";

    stringBuilder.AppendLine($"{indent}// Resolve {optionsTypeName} from configuration section \"{sectionKey}\"");
    stringBuilder.AppendLine($"{indent}{innerTypeName} {valueVarName} = {configurationExpression}.GetSection(\"{sectionKey}\").Get<{innerTypeName}>() ?? new();");

    if (validatorTypeName is not null)
    {
      string validatorVarName = $"__optionsValidator{varName}";
      string resultVarName = $"__optionsValidationResult{varName}";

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
    string typeName = CSharpIdentifierUtils.WithoutGlobalPrefix(fullTypeName);

    int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
    if (lastDot >= 0)
      typeName = typeName[(lastDot + 1)..];

    return typeName;
  }

  internal static string GetConfigurationSectionKey(string innerTypeName)
  {
    string className = CSharpIdentifierUtils.WithoutGlobalPrefix(innerTypeName);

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
}
