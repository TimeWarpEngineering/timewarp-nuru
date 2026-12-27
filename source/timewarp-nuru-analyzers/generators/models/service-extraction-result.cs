#region Purpose
// Generator model for extension-method calls that register services opaquely to source-generated DI.
#endregion

#region Design
// - `ExtensionMethodCall` records calls such as `AddLogging` and `AddHttpClient` that register services
//   internally and are opaque to source-gen DI; `LocationInfo` holds a value-equatable `LocationInfo`,
//   not a Roslyn `Location`, so the record keeps value equality across edits and does not defeat the emit cache.
// - `HttpClientConfiguration.ClientName` is null for typed clients; `ConfigurationLambdaBody` is emitted
//   verbatim; `LambdaParameterName` defaults to `client`.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ExtensionMethodCall(
  string MethodName,
  LocationInfo? LocationInfo);

public sealed record HttpClientConfiguration(
  string? ClientName,
  string? ServiceTypeName,
  string? ImplementationTypeName,
  string? ConfigurationLambdaBody,
  string LambdaParameterName = "client"
);

public sealed record ServiceExtractionResult(
  EquatableArray<ServiceDefinition> ServicesEquatableArray,
  EquatableArray<ExtensionMethodCall> ExtensionMethodsEquatableArray,
  EquatableArray<HttpClientConfiguration> HttpClientConfigurationsEquatableArray)
{
  public static ServiceExtractionResult EmptyServiceExtractionResult => new([], [], []);

  public static ServiceExtractionResult FromServices(EquatableArray<ServiceDefinition> servicesEquatableArray) =>
    new(servicesEquatableArray, [], []);
}
