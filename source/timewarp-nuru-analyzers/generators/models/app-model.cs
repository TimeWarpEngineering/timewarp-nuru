#region Purpose
// Top-level design-time IR of a CLI application, passed from the extractors to the emitters.
#endregion

#region Design
// - `CommitHash` and `CommitDate` come from TimeWarp.Build.Tasks and may be null.
// - `Version` is the assembly informational version, falling back to the assembly version.
// - `BuildLocation` is the source location of the `Build()` call and is the unique identity of the app.
// - `DiscoverEndpoints` means every `[NuruRoute]` class in the compilation is included;
//   `ExplicitEndpointTypes` holds fully qualified names from `Map<T>()` calls.
// - `DiscoverEndpointsLocation` is the location of an unfiltered `DiscoverEndpoints()` call, reported by NURU_A003.
// - `UseMicrosoftDependencyInjection` selects runtime DI; `ConfigureServicesLambdaBody` is the raw lambda
//   body kept so it can be invoked at runtime only in that case.
// - `ExtensionMethods` records extension calls found in `ConfigureServices` so NURU052 warnings can be raised.
// - `UseDirectInvoke` means nested handlers are invoked directly instead of through TimeWarp.Mediator.
// - `VerbatimRendererOutput` means renderer text is written with Write and no added newline.
// - `ProblemRendererForErrors` routes CLI binding errors through the app's problem renderer.
// - `BuildSite` is the intercepted `Build()` call used to attach the capabilities catalog.
// - `McpRoute` (TimeWarp.Nuru.McpHost) and `ServeRoute` (TimeWarp.Nuru.Daemon) are null unless the matching
//   `AddMcpRoute()` / `AddServeRoute()` call was made.
// - `InterceptSitesByMethod` groups intercept sites by method name, e.g. `RunAsync` and `RunReplAsync`.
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
  HelpModel? HelpOptions,
  bool HasRepl,
  ReplModel? ReplOptions,
  bool HasConfiguration,
  bool HasCheckUpdatesRoute,
  EquatableArray<RouteDefinition> Routes,
  EquatableArray<BehaviorDefinition> Behaviors,
  EquatableArray<ServiceDefinition> Services,
  EquatableArray<InterceptSiteGroup> InterceptSitesByMethod,
  EquatableArray<string> UserUsings,
  EquatableArray<CustomConverterDefinition> CustomConverters,
  LoggingConfiguration? LoggingConfiguration,
  bool DiscoverEndpoints = false,
  EquatableArray<string> ExplicitEndpointTypes = default,
  string? BuildLocation = null,
  bool HasTelemetry = false,
  TelemetryModel? TelemetryOptions = null,
  bool HasCompletion = false,
  bool UseMicrosoftDependencyInjection = false,
  string? ConfigureServicesLambdaBody = null,
  EquatableArray<ExtensionMethodCall> ExtensionMethods = default,
  EquatableArray<HttpClientConfiguration> HttpClientConfigurations = default,
  EquatableArray<string> FilterGroupTypeNames = default,
  bool UseDirectInvoke = false,
  bool VerbatimRendererOutput = false,
  bool ProblemRendererForErrors = false,
  BuildInterceptSite? BuildSite = null,
  McpRouteModel? McpRoute = null,
  ServeRouteModel? ServeRoute = null,
  LocationInfo? DiscoverEndpointsLocation = null,
  string? BuildFilePath = null)
{
  public static AppModel Empty(EquatableArray<InterceptSiteGroup> interceptSitesByMethod) => new(
    VariableName: null,
    Name: null,
    Description: null,
    AiPrompt: null,
    Version: null,
    CommitHash: null,
    CommitDate: null,
    HasHelp: false,
    HelpOptions: null,
    HasRepl: false,
    ReplOptions: null,
    HasConfiguration: false,
    HasCheckUpdatesRoute: false,
    Routes: [],
    Behaviors: [],
    Services: [],
    InterceptSitesByMethod: interceptSitesByMethod,
    UserUsings: [],
    CustomConverters: [],
    LoggingConfiguration: null,
    DiscoverEndpoints: false,
    ExplicitEndpointTypes: [],
    HttpClientConfigurations: [],
    FilterGroupTypeNames: []);

  public static AppModel Empty(string methodName, InterceptSiteModel interceptSite) =>
    Empty([new InterceptSiteGroup(methodName, [interceptSite])]);

  public bool HasRoutes => Routes.Length > 0;

  public bool HasBehaviors => Behaviors.Length > 0;

  public bool HasServices => Services.Length > 0;

  public bool HasLogging => LoggingConfiguration is not null;

  public bool HasHttpClients => !HttpClientConfigurations.IsDefaultOrEmpty;

  public IEnumerable<RouteDefinition> RoutesBySpecificity =>
    Routes.OrderByDescending(r => r.ComputedSpecificity);

  public IEnumerable<RouteDefinition> Queries =>
    Routes.Where(r => r.MessageType == "Query");

  public IEnumerable<RouteDefinition> Commands =>
    Routes.Where(r => r.MessageType is "Command" or "IdempotentCommand");
}
