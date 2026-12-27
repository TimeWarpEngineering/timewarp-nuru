#region Purpose
// Top-level design-time IR of a CLI application, passed from the extractors to the emitters.
#endregion

#region Design
// - `CommitHash` and `CommitDate` come from TimeWarp.Build.Tasks and may be null.
// - `Version` is the assembly informational version, falling back to the assembly version.
// - `BuildLocation` is the source location of the `Build()` call and is the unique identity of the app.
// - `DiscoverEndpoints` means every `[NuruRoute]` class in the compilation is included;
//   `ExplicitEndpointTypesEquatableArray` holds fully qualified names from `Map<T>()` calls.
// - `DiscoverEndpointsLocationInfo` is the location of an unfiltered `DiscoverEndpoints()` call, reported by NURU_A003.
// - `UseMicrosoftDependencyInjection` selects runtime DI; `ConfigureServicesBodiesEquatableArray` stores each raw lambda
//   body kept so it can be invoked at runtime only in that case.
// - `ExtensionMethodsEquatableArray` records extension calls found in `ConfigureServices` so NURU052 warnings can be raised.
// - `UseDirectInvoke` means nested handlers are invoked directly instead of through TimeWarp.Mediator.
// - `VerbatimRendererOutput` means renderer text is written with Write and no added newline.
// - `ProblemRendererForErrors` routes CLI binding errors through the app's problem renderer.
// - `BuildInterceptSite` is the intercepted `Build()` call used to attach the capabilities catalog.
// - `McpRouteModel` (TimeWarp.Nuru.McpHost) and `ServeRouteModel` (TimeWarp.Nuru.Daemon) are null unless the matching
//   `AddMcpRoute()` / `AddServeRoute()` call was made.
// - `InterceptSitesByMethodEquatableArray` groups intercept sites by method name, e.g. `RunAsync` and `RunReplAsync`.
// - `Commands` matches message types `Command` and `IdempotentCommand`; `Queries` matches `Query`.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record AppModel(
  string? VariableName,
  string? Name,
  string? Description,
  string? AiPrompt,
  string? Version,
  string? CommitHash,
  string? CommitDate,
  bool HasHelp,
  HelpModel? OptionsHelpModel,
  bool HasRepl,
  ReplModel? OptionsReplModel,
  bool HasConfiguration,
  bool HasCheckUpdatesRoute,
  EquatableArray<RouteDefinition> RoutesEquatableArray,
  EquatableArray<BehaviorDefinition> BehaviorsEquatableArray,
  EquatableArray<ServiceDefinition> ServicesEquatableArray,
  EquatableArray<InterceptSiteGroup> InterceptSitesByMethodEquatableArray,
  EquatableArray<string> UserUsingsEquatableArray,
  EquatableArray<CustomConverterDefinition> CustomConvertersEquatableArray,
  LoggingConfiguration? LoggingConfiguration,
  bool DiscoverEndpoints = false,
  EquatableArray<string> ExplicitEndpointTypesEquatableArray = default,
  string? BuildLocation = null,
  bool HasTelemetry = false,
  TelemetryModel? OptionsTelemetryModel = null,
  bool HasCompletion = false,
  bool UseMicrosoftDependencyInjection = false,
  EquatableArray<string> ConfigureServicesBodiesEquatableArray = default,
  EquatableArray<ExtensionMethodCall> ExtensionMethodsEquatableArray = default,
  EquatableArray<HttpClientConfiguration> HttpClientConfigurationsEquatableArray = default,
  EquatableArray<string> FilterGroupTypeNamesEquatableArray = default,
  bool UseDirectInvoke = false,
  bool VerbatimRendererOutput = false,
  bool ProblemRendererForErrors = false,
  BuildInterceptSite? BuildInterceptSite = null,
  McpRouteModel? McpRouteModel = null,
  ServeRouteModel? ServeRouteModel = null,
  LocationInfo? DiscoverEndpointsLocationInfo = null,
  string? BuildFilePath = null)
{
  public static AppModel Empty(EquatableArray<InterceptSiteGroup> interceptSitesByMethodEquatableArray) => new(
    VariableName: null,
    Name: null,
    Description: null,
    AiPrompt: null,
    Version: null,
    CommitHash: null,
    CommitDate: null,
    HasHelp: false,
    OptionsHelpModel: null,
    HasRepl: false,
    OptionsReplModel: null,
    HasConfiguration: false,
    HasCheckUpdatesRoute: false,
    RoutesEquatableArray: [],
    BehaviorsEquatableArray: [],
    ServicesEquatableArray: [],
    InterceptSitesByMethodEquatableArray: interceptSitesByMethodEquatableArray,
    UserUsingsEquatableArray: [],
    CustomConvertersEquatableArray: [],
    LoggingConfiguration: null,
    DiscoverEndpoints: false,
    ExplicitEndpointTypesEquatableArray: [],
    HttpClientConfigurationsEquatableArray: [],
    FilterGroupTypeNamesEquatableArray: []);

  public static AppModel Empty(string methodName, InterceptSiteModel interceptSiteModel) =>
    Empty([new InterceptSiteGroup(methodName, [interceptSiteModel])]);

  public bool HasRoutes => RoutesEquatableArray.Length > 0;

  public bool HasBehaviors => BehaviorsEquatableArray.Length > 0;

  public bool HasServices => ServicesEquatableArray.Length > 0;

  public bool HasLogging => LoggingConfiguration is not null;

  public bool HasHttpClients => !HttpClientConfigurationsEquatableArray.IsDefaultOrEmpty;

  public IEnumerable<RouteDefinition> RoutesBySpecificity =>
    RoutesEquatableArray.OrderByDescending(routeDefinition => routeDefinition.ComputedSpecificity);

  public IEnumerable<RouteDefinition> Queries =>
    RoutesEquatableArray.Where(routeDefinition => routeDefinition.MessageType == "Query");

  public IEnumerable<RouteDefinition> Commands =>
    RoutesEquatableArray.Where(routeDefinition => routeDefinition.MessageType is "Command" or "IdempotentCommand");
}
