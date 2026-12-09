#region Purpose
// Generator model for extension-method calls that register services opaquely to source-generated DI.
#endregion

#region Design
// - `ExtensionMethodCall` records calls such as `AddLogging` and `AddHttpClient` that register services
//   internally and are opaque to source-gen DI; `Location` is a `LocationInfo`, not a Roslyn `Location`, so
//   the record keeps value equality across edits and does not defeat the emit cache.
// - `HttpClientConfiguration.ClientName` is null for typed clients; `ConfigurationLambdaBody` is emitted
//   verbatim; `LambdaParameterName` defaults to `client`.
// - `Merge` concatenates services, extension calls and HttpClient configurations.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ExtensionMethodCall(
  string MethodName,
  LocationInfo? Location);

public sealed record HttpClientConfiguration(
  string? ClientName,
  string? ServiceTypeName,
  string? ImplementationTypeName,
  string? ConfigurationLambdaBody,
  string LambdaParameterName = "client"
);

public sealed record ServiceExtractionResult(
  EquatableArray<ServiceDefinition> Services,
  EquatableArray<ExtensionMethodCall> ExtensionMethods,
  EquatableArray<HttpClientConfiguration> HttpClientConfigurations)
{
  public static ServiceExtractionResult Empty => new([], [], []);

  public static ServiceExtractionResult FromServices(EquatableArray<ServiceDefinition> services) =>
    new(services, [], []);

  public ServiceExtractionResult Merge(ServiceExtractionResult other)
  {
    ArgumentNullException.ThrowIfNull(other);

    return new ServiceExtractionResult(
      Services.AddRange(other.Services),
      ExtensionMethods.AddRange(other.ExtensionMethods),
      HttpClientConfigurations.AddRange(other.HttpClientConfigurations));
  }
}
