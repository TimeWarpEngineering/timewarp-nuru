#region Purpose
// Generator model for constructor parameters used by source-generated dependency resolution.
#endregion

#region Design
// - `ConstructorDependencyTypes` is the older type-name-only list kept for compatibility;
//   `ConstructorParameters` holds the detailed parameters (name, type, default). `HasConstructorDependencies`
//   is true if either is non-empty.
// - `IsFactoryRegistration` means a factory delegate registered it; `IsInternalType` means the implementation
//   is internal.
// - `RegistrationLocation` is a value-equatable `LocationInfo` used for error reporting.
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

public sealed record ServiceDefinition(
  string ServiceTypeName,
  string ImplementationTypeName,
  ServiceLifetime Lifetime,
  EquatableArray<string> ConstructorDependencyTypes = default,
  EquatableArray<ConstructorParameter> ConstructorParameters = default,
  bool IsFactoryRegistration = false,
  bool IsInternalType = false,
  LocationInfo? RegistrationLocation = null)
{
  public bool HasConstructorDependencies =>
    (!ConstructorDependencyTypes.IsDefaultOrEmpty && ConstructorDependencyTypes.Length > 0) ||
    (!ConstructorParameters.IsDefaultOrEmpty && ConstructorParameters.Length > 0);

  public static ServiceDefinition Singleton(
    string serviceType,
    string implementationType,
    EquatableArray<string> constructorDependencyTypes = default,
    EquatableArray<ConstructorParameter> constructorParameters = default,
    bool isFactoryRegistration = false,
    bool isInternalType = false,
    LocationInfo? registrationLocation = null) => new(
    ServiceTypeName: serviceType,
    ImplementationTypeName: implementationType,
    Lifetime: ServiceLifetime.Singleton,
    ConstructorDependencyTypes: constructorDependencyTypes,
    ConstructorParameters: constructorParameters,
    IsFactoryRegistration: isFactoryRegistration,
    IsInternalType: isInternalType,
    RegistrationLocation: registrationLocation);

  public static ServiceDefinition Scoped(
    string serviceType,
    string implementationType,
    EquatableArray<string> constructorDependencyTypes = default,
    EquatableArray<ConstructorParameter> constructorParameters = default,
    bool isFactoryRegistration = false,
    bool isInternalType = false,
    LocationInfo? registrationLocation = null) => new(
    ServiceTypeName: serviceType,
    ImplementationTypeName: implementationType,
    Lifetime: ServiceLifetime.Scoped,
    ConstructorDependencyTypes: constructorDependencyTypes,
    ConstructorParameters: constructorParameters,
    IsFactoryRegistration: isFactoryRegistration,
    IsInternalType: isInternalType,
    RegistrationLocation: registrationLocation);

  public static ServiceDefinition Transient(
    string serviceType,
    string implementationType,
    EquatableArray<string> constructorDependencyTypes = default,
    EquatableArray<ConstructorParameter> constructorParameters = default,
    bool isFactoryRegistration = false,
    bool isInternalType = false,
    LocationInfo? registrationLocation = null) => new(
    ServiceTypeName: serviceType,
    ImplementationTypeName: implementationType,
    Lifetime: ServiceLifetime.Transient,
    ConstructorDependencyTypes: constructorDependencyTypes,
    ConstructorParameters: constructorParameters,
    IsFactoryRegistration: isFactoryRegistration,
    IsInternalType: isInternalType,
    RegistrationLocation: registrationLocation);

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
