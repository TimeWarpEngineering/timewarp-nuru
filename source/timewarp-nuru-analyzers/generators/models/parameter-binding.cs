#region Purpose
// Generator model for how a handler parameter binds from route data or services.
#endregion

#region Design
// - `SourceName` is the segment name, option name or service type; for a service it is the configuration key
//   when one is given (from `[ConfigurationKey]` or convention), otherwise the service type name.
// - `IsArray` marks repeated options; a catch-all binding is always an optional array because it may be empty.
// - Flag bindings are optional booleans that default to `"false"` unless the handler parameter has a C# default.
// - `ValidatorTypeName` is only for `IOptions<T>`: the type implementing `IValidateOptions<T>`.
// - `IsEnumType` is true when the element type uses `EnumTypeConverter` (enum, nullable enum, or an array or
//   collection of either).
// - `IsFromRoute` covers Parameter, Option, Flag and CatchAll; Service and CancellationToken are injected.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ParameterBinding(
  string ParameterName,
  string ParameterTypeName,
  BindingSource BindingSource,
  string SourceName,
  bool IsOptional,
  bool IsArray,
  string? DefaultValueExpression,
  bool RequiresConversion,
  string? ConverterTypeName,
  string? ValidatorTypeName = null,
  bool IsEnumType = false)
{
  public static ParameterBinding FromParameter(
    string parameterName,
    string typeName,
    string segmentName,
    bool isOptional = false,
    string? defaultValue = null,
    bool requiresConversion = false,
    bool isEnumType = false)
  {
    return new ParameterBinding(
      ParameterName: parameterName,
      ParameterTypeName: typeName,
      BindingSource: BindingSource.Parameter,
      SourceName: segmentName,
      IsOptional: isOptional,
      IsArray: false,
      DefaultValueExpression: defaultValue,
      RequiresConversion: requiresConversion,
      ConverterTypeName: null,
      IsEnumType: isEnumType);
  }

  public static ParameterBinding FromOption(
    string parameterName,
    string typeName,
    string optionName,
    bool isOptional = false,
    bool isArray = false,
    string? defaultValue = null,
    bool requiresConversion = false,
    bool isEnumType = false)
  {
    return new ParameterBinding(
      ParameterName: parameterName,
      ParameterTypeName: typeName,
      BindingSource: BindingSource.Option,
      SourceName: optionName,
      IsOptional: isOptional,
      IsArray: isArray,
      DefaultValueExpression: defaultValue,
      RequiresConversion: requiresConversion,
      ConverterTypeName: null,
      IsEnumType: isEnumType);
  }

  public static ParameterBinding FromFlag(
    string parameterName,
    string optionName)
  {
    return new ParameterBinding(
      ParameterName: parameterName,
      ParameterTypeName: "global::System.Boolean",
      BindingSource: BindingSource.Flag,
      SourceName: optionName,
      IsOptional: true,
      IsArray: false,
      DefaultValueExpression: "false",
      RequiresConversion: false,
      ConverterTypeName: null);
  }

  public static ParameterBinding FromService(
    string parameterName,
    string serviceTypeName,
    bool isOptional = false,
    string? configurationKey = null,
    string? validatorTypeName = null)
  {
    return new ParameterBinding(
      ParameterName: parameterName,
      ParameterTypeName: serviceTypeName,
      BindingSource: BindingSource.Service,
      SourceName: configurationKey ?? serviceTypeName,
      IsOptional: isOptional,
      IsArray: false,
      DefaultValueExpression: null,
      RequiresConversion: false,
      ConverterTypeName: null,
      ValidatorTypeName: validatorTypeName);
  }

  public static ParameterBinding ForCancellationToken(string parameterName = "cancellationToken")
  {
    return new ParameterBinding(
      ParameterName: parameterName,
      ParameterTypeName: "global::System.Threading.CancellationToken",
      BindingSource: BindingSource.CancellationToken,
      SourceName: "CancellationToken",
      IsOptional: false,
      IsArray: false,
      DefaultValueExpression: null,
      RequiresConversion: false,
      ConverterTypeName: null);
  }

  public static ParameterBinding FromCatchAll(
    string parameterName,
    string typeName,
    string segmentName)
  {
    return new ParameterBinding(
      ParameterName: parameterName,
      ParameterTypeName: typeName,
      BindingSource: BindingSource.CatchAll,
      SourceName: segmentName,
      IsOptional: true,
      IsArray: true,
      DefaultValueExpression: null,
      RequiresConversion: false,
      ConverterTypeName: null);
  }

  public bool HasDefaultValue => DefaultValueExpression is not null;

  public bool IsFromRoute => BindingSource is BindingSource.Parameter
    or BindingSource.Option
    or BindingSource.Flag
    or BindingSource.CatchAll;

  public string ShortTypeName
  {
    get
    {
      string typeName = ParameterTypeName;

      if (typeName.StartsWith("global::", StringComparison.Ordinal))
        typeName = typeName[8..];

      int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
      if (lastDot >= 0)
        typeName = typeName[(lastDot + 1)..];

      return typeName;
    }
  }
}

public enum BindingSource
{
  Parameter,

  Option,

  Flag,

  CatchAll,

  Service,

  CancellationToken
}
