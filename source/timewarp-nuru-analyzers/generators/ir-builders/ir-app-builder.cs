#region Purpose
// IR builder that mirrors the NuruAppBuilder DSL for semantic interpretation.
#endregion
#region Design
// Used by the DslInterpreter to "execute" the DSL at design time, accumulating state for an AppModel.
// Key design:
// - Method names mirror DSL methods exactly
// - Build() marks as built but doesn't finalize (for RunAsync intercept sites)
// - FinalizeModel() creates the actual AppModel and throws if Build() was not called; call it only after
//   every RunAsync() site has been captured.
// - UseTelemetry() registers TelemetryBehavior as the outermost behavior, once: command spans and metrics
//   come from TelemetryBehavior, so the generator has one span mechanism. It goes first so its span wraps
//   every other behavior; an app that already adds TelemetryBehavior keeps its own position and gets no
//   second copy.
// - An invalid route pattern is reported as a diagnostic by the interpreter and is never registered.
// - AddInterceptSite ignores a site already recorded, because the statement walk and the entry point pass in
//   DslInterpreter can both find the same call.
// - Version, CommitHash and CommitDate are left null here and populated later from AssemblyMetadataExtractor;
//   UserUsings are populated by AppExtractor, not the builder.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed partial class IrAppBuilder : IrRouteSource
{
  private const string TelemetryBehaviorTypeName = "global::TimeWarp.Nuru.TelemetryBehavior";

  private string? VariableName;
  private string? Name;
  private string? Description;
  private string? AiPrompt;
  private bool HasHelp;
  private HelpModel? OptionsHelpModel;
  private bool HasRepl;
  private bool AutoStartWhenEmpty;
  private bool HasConfiguration;
  private bool HasCheckUpdatesRoute;
  private McpRouteModel? McpRouteModel;
  private ServeRouteModel? ServeRouteModel;
  private LoggingConfiguration? LoggingConfiguration;
  private readonly List<RouteDefinition> Routes = [];
  private readonly List<BehaviorDefinition> Behaviors = [];
  private readonly List<ServiceDefinition> Services = [];
  private readonly Dictionary<string, List<InterceptSiteModel>> InterceptSitesByMethod = [];
  private readonly List<CustomConverterDefinition> CustomConverters = [];
  private bool IsBuilt;
  private BuildInterceptSite? BuildInterceptSite;
  private bool DiscoverEndpointsEnabled;
  private LocationInfo? DiscoverEndpointsLocationInfo;
  private bool TelemetryEnabled;
  private TelemetryModel? OptionsTelemetryModel;
  private bool CompletionEnabled;
  private bool MicrosoftDependencyInjectionEnabled;
  private bool DirectInvokeEnabled;
  private bool VerbatimRendererOutputEnabled;
  private bool ProblemRendererForErrorsEnabled;
  private readonly List<string> ConfigureServicesBodies = [];
  private readonly List<string> ExplicitEndpointTypes = [];
  private readonly List<ExtensionMethodCall> ExtensionMethods = [];
  private readonly List<string> FilterGroupTypeNames = [];
  private readonly List<HttpClientConfiguration> HttpClientConfigurations = [];

  public void SetVariableName(string variableName)
  {
    VariableName = variableName;
  }

  public void WithName(string name)
  {
    Name = name;
  }

  public void WithDescription(string description)
  {
    Description = description;
  }

  public void WithAiPrompt(string aiPrompt)
  {
    AiPrompt = aiPrompt;
  }

  public void ConfigureHelp(HelpModel optionsHelpModel)
  {
    HasHelp = true;
    OptionsHelpModel = optionsHelpModel;
  }

  public void AddRepl(bool autoStartWhenEmpty = false)
  {
    HasRepl = true;
    AutoStartWhenEmpty = autoStartWhenEmpty;
  }

  public void AddConfiguration()
  {
    HasConfiguration = true;
  }

  public void SetLoggingConfiguration(LoggingConfiguration loggingConfiguration)
  {
    LoggingConfiguration = loggingConfiguration;
  }

  public void AddHttpClientConfiguration(HttpClientConfiguration httpClientConfiguration)
  {
    HttpClientConfigurations.Add(httpClientConfiguration);
  }

  public void AddCheckUpdatesRoute()
  {
    HasCheckUpdatesRoute = true;
  }

  public void AddMcpRoute(McpRouteModel mcpRouteModel)
  {
    McpRouteModel = mcpRouteModel;
  }

  public void AddServeRoute(ServeRouteModel serveRouteModel)
  {
    ServeRouteModel = serveRouteModel;
  }

  public void DiscoverEndpoints(LocationInfo? callLocationInfo = null)
  {
    DiscoverEndpointsEnabled = true;
    DiscoverEndpointsLocationInfo ??= callLocationInfo;
  }

  public void DiscoverEndpoints(ImmutableArray<string> groupTypeNames)
  {
    DiscoverEndpointsEnabled = true;
    FilterGroupTypeNames.AddRange(groupTypeNames);
  }

  public void MapEndpoint(string endpointTypeName)
  {
    ExplicitEndpointTypes.Add(endpointTypeName);
  }

  public void AddInterceptSite(string methodName, InterceptSiteModel interceptSiteModel)
  {
    if (!InterceptSitesByMethod.TryGetValue(methodName, out List<InterceptSiteModel>? sites))
    {
      sites = [];
      InterceptSitesByMethod[methodName] = sites;
    }

    if (!sites.Contains(interceptSiteModel))
      sites.Add(interceptSiteModel);
  }

  public void Build(BuildInterceptSite? buildInterceptSite = null)
  {
    IsBuilt = true;
    BuildInterceptSite ??= buildInterceptSite;
  }

  public AppModel FinalizeModel()
  {
    if (!IsBuilt)
    {
      throw new InvalidOperationException("Build() must be called before FinalizeModel().");
    }

    return new AppModel(
      VariableName: VariableName,
      Name: Name,
      Description: Description,
      AiPrompt: AiPrompt,
      Version: null,
      CommitHash: null,
      CommitDate: null,
      HasHelp: HasHelp,
      OptionsHelpModel: OptionsHelpModel,
      HasRepl: HasRepl,
      AutoStartWhenEmpty: AutoStartWhenEmpty,
      HasConfiguration: HasConfiguration,
      HasCheckUpdatesRoute: HasCheckUpdatesRoute,
      RoutesEquatableArray: [.. Routes],
      BehaviorsEquatableArray: [.. EffectiveBehaviors()],
      ServicesEquatableArray: [.. Services],
      InterceptSitesByMethodEquatableArray: [.. InterceptSitesByMethod.Select(keyValuePair => new InterceptSiteGroup(keyValuePair.Key, [.. keyValuePair.Value]))],
      UserUsingsEquatableArray: [],
      CustomConvertersEquatableArray: [.. CustomConverters],
      LoggingConfiguration: LoggingConfiguration,
      DiscoverEndpoints: DiscoverEndpointsEnabled,
      ExplicitEndpointTypesEquatableArray: [.. ExplicitEndpointTypes],
      HasTelemetry: TelemetryEnabled,
      OptionsTelemetryModel: OptionsTelemetryModel,
      HasCompletion: CompletionEnabled,
      UseMicrosoftDependencyInjection: MicrosoftDependencyInjectionEnabled,
      ConfigureServicesBodiesEquatableArray: [.. ConfigureServicesBodies],
      ExtensionMethodsEquatableArray: [.. ExtensionMethods],
      HttpClientConfigurationsEquatableArray: [.. HttpClientConfigurations],
      FilterGroupTypeNamesEquatableArray: [.. FilterGroupTypeNames],
      UseDirectInvoke: DirectInvokeEnabled,
      VerbatimRendererOutput: VerbatimRendererOutputEnabled,
      ProblemRendererForErrors: ProblemRendererForErrorsEnabled,
      BuildInterceptSite: BuildInterceptSite,
      McpRouteModel: McpRouteModel,
      ServeRouteModel: ServeRouteModel,
      DiscoverEndpointsLocationInfo: DiscoverEndpointsLocationInfo);
  }

  private IEnumerable<BehaviorDefinition> EffectiveBehaviors()
  {
    TelemetryModel telemetryModel = OptionsTelemetryModel ?? TelemetryModel.DefaultTelemetryModel;
    bool addTelemetryBehavior = TelemetryEnabled
      && (telemetryModel.EnableTracing || telemetryModel.EnableMetrics)
      && !Behaviors.Exists(static behaviorDefinition => behaviorDefinition.FullTypeName == TelemetryBehaviorTypeName);

    return addTelemetryBehavior
      ? Behaviors.Prepend(BehaviorDefinition.ForAll(TelemetryBehaviorTypeName))
      : Behaviors;
  }

  internal override Action<RouteDefinition> RegisterRoute => Routes.Add;
}
