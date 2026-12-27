#region Purpose
// Generator model for constructor parameters used by source-generated dependency resolution.
#endregion

#region Design
// - `ConstructorDependencyTypesEquatableArray` is the older type-name-only list kept for compatibility;
//   `ConstructorParametersEquatableArray` holds the detailed parameters (name, type, default). `HasConstructorDependencies`
//   is true if either is non-empty.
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
  EquatableArray<string> ConstructorDependencyTypesEquatableArray = default,
  EquatableArray<ConstructorParameter> ConstructorParametersEquatableArray = default,
  ServiceRegistrationKind ServiceRegistrationKind = ServiceRegistrationKind.Type,
  bool IsInternalType = false,
  LocationInfo? RegistrationLocationInfo = null)
{
  public bool CanConstruct => ServiceRegistrationKind == ServiceRegistrationKind.Type && !IsInternalType;

  public bool HasConstructorDependencies =>
    (!ConstructorDependencyTypesEquatableArray.IsDefaultOrEmpty && ConstructorDependencyTypesEquatableArray.Length > 0) ||
    (!ConstructorParametersEquatableArray.IsDefaultOrEmpty && ConstructorParametersEquatableArray.Length > 0);

  public static ServiceDefinition Singleton(
    string serviceType,
    string implementationType,
    EquatableArray<string> constructorDependencyTypesEquatableArray = default,
    EquatableArray<ConstructorParameter> constructorParametersEquatableArray = default,
    bool isFactoryRegistration = false,
    bool isInternalType = false,
    LocationInfo? registrationLocationInfo = null) => new(
    ServiceTypeName: serviceType,
    ImplementationTypeName: implementationType,
    ServiceLifetime: ServiceLifetime.Singleton,
    ConstructorDependencyTypesEquatableArray: constructorDependencyTypesEquatableArray,
    ConstructorParametersEquatableArray: constructorParametersEquatableArray,
    ServiceRegistrationKind: isFactoryRegistration ? ServiceRegistrationKind.Factory : ServiceRegistrationKind.Type,
    IsInternalType: isInternalType,
    RegistrationLocationInfo: registrationLocationInfo);

  public static ServiceDefinition Scoped(
    string serviceType,
    string implementationType,
    EquatableArray<string> constructorDependencyTypesEquatableArray = default,
    EquatableArray<ConstructorParameter> constructorParametersEquatableArray = default,
    bool isFactoryRegistration = false,
    bool isInternalType = false,
    LocationInfo? registrationLocationInfo = null) => new(
    ServiceTypeName: serviceType,
    ImplementationTypeName: implementationType,
    ServiceLifetime: ServiceLifetime.Scoped,
    ConstructorDependencyTypesEquatableArray: constructorDependencyTypesEquatableArray,
    ConstructorParametersEquatableArray: constructorParametersEquatableArray,
    ServiceRegistrationKind: isFactoryRegistration ? ServiceRegistrationKind.Factory : ServiceRegistrationKind.Type,
    IsInternalType: isInternalType,
    RegistrationLocationInfo: registrationLocationInfo);

  public static ServiceDefinition Transient(
    string serviceType,
    string implementationType,
    EquatableArray<string> constructorDependencyTypesEquatableArray = default,
    EquatableArray<ConstructorParameter> constructorParametersEquatableArray = default,
    bool isFactoryRegistration = false,
    bool isInternalType = false,
    LocationInfo? registrationLocationInfo = null) => new(
    ServiceTypeName: serviceType,
    ImplementationTypeName: implementationType,
    ServiceLifetime: ServiceLifetime.Transient,
    ConstructorDependencyTypesEquatableArray: constructorDependencyTypesEquatableArray,
    ConstructorParametersEquatableArray: constructorParametersEquatableArray,
    ServiceRegistrationKind: isFactoryRegistration ? ServiceRegistrationKind.Factory : ServiceRegistrationKind.Type,
    IsInternalType: isInternalType,
    RegistrationLocationInfo: registrationLocationInfo);

  public string ShortServiceTypeName => GetShortName(ServiceTypeName);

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
