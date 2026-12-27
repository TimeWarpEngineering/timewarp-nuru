#region Purpose
// Generator model for constructor parameters used by source-generated dependency resolution.
#endregion

#region Design
// - `ConstructorParametersEquatableArray` holds the dependency's name, type and default value.
// - Only type mappings can be constructed by source-generated DI.
// - `RegistrationLocationInfo` is a value-equatable `LocationInfo` used for error reporting.
// - `ServiceLifetime` is the model's own enum, not public API. `Scoped` is one instance per CLI invocation
//   (per command in the REPL). `SessionScoped` is per invocation, or per REPL session disposed at exit.
//   `CommandScoped` is per invocation or per REPL command, disposed after that command.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ConstructorParameter(
  string ParameterName,
  string TypeName,
  bool HasDefaultValue = false,
  string? DefaultValue = null)
{
  public string ShortTypeName => GetShortName(TypeName);

  private static string GetShortName(string typeName)
  {
    if (typeName.StartsWith("global::", StringComparison.Ordinal))
      typeName = typeName[8..];

    int genericIndex = typeName.IndexOf('<', StringComparison.Ordinal);
    if (genericIndex >= 0)
    {
      string beforeGeneric = typeName[..genericIndex];
      int lastDot = beforeGeneric.LastIndexOf('.', StringComparison.Ordinal);
      return lastDot >= 0 ? beforeGeneric[(lastDot + 1)..] + typeName[genericIndex..] : typeName;
    }

    int lastDotIndex = typeName.LastIndexOf('.', StringComparison.Ordinal);
    return lastDotIndex >= 0 ? typeName[(lastDotIndex + 1)..] : typeName;
  }
}

public enum ServiceRegistrationKind
{
  Type,
  Factory,
  Instance
}

public sealed record ServiceDefinition(
  string ServiceTypeName,
  string ImplementationTypeName,
  ServiceLifetime ServiceLifetime,
  EquatableArray<ConstructorParameter> ConstructorParametersEquatableArray = default,
  ServiceRegistrationKind ServiceRegistrationKind = ServiceRegistrationKind.Type,
  bool IsInternalType = false,
  LocationInfo? RegistrationLocationInfo = null)
{
  public bool CanConstruct => ServiceRegistrationKind == ServiceRegistrationKind.Type && !IsInternalType;

  public bool HasConstructorDependencies => !ConstructorParametersEquatableArray.IsDefaultOrEmpty;

  public string ShortImplementationTypeName => GetShortName(ImplementationTypeName);

  private static string GetShortName(string typeName)
  {
    if (typeName.StartsWith("global::", StringComparison.Ordinal))
      typeName = typeName[8..];

    int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
    return lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
  }
}

public enum ServiceLifetime
{
  Singleton,

  Scoped,

  Transient,

  SessionScoped,

  CommandScoped
}
