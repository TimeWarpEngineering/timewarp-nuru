#region Purpose
// IR builder that mirrors the NuruAppBuilder DSL for semantic interpretation.
#endregion
#region Design
// Used by the DslInterpreter to "execute" the DSL at design time, accumulating state for an AppModel.
// Key design:
// - CRTP pattern matches NuruAppBuilder<TSelf>
// - Method names mirror DSL methods exactly
// - Build() marks as built but doesn't finalize (for RunAsync intercept sites)
// - FinalizeModel() creates the actual AppModel and throws if Build() was not called; call it only after
//   every RunAsync() site has been captured.
// - Implements IIrAppBuilder for polymorphic dispatch in interpreter
// - UseTelemetry() registers TelemetryBehavior as the outermost behavior, once: command spans and metrics
//   come from TelemetryBehavior, so the generator has one span mechanism. It goes first so its span wraps
//   every other behavior; an app that already adds TelemetryBehavior keeps its own position and gets no
//   second copy.
// - An invalid route pattern is reported as a diagnostic by the interpreter and is never registered.
// - AddInterceptSite ignores a site already recorded, because the statement walk and the entry point pass in
//   DslInterpreter can both find the same call.
// - Version, CommitHash and CommitDate are left null here and populated later from AssemblyMetadataExtractor;
//   UserUsings are populated by AppExtractor, not the builder.
// - The public methods return the concrete TSelf for direct use; explicit interface implementations return
//   interface types for polymorphic dispatch in DslInterpreter.
#endregion

namespace TimeWarp.Nuru.Generators;

public partial class IrAppBuilder<TSelf> : IIrAppBuilder where TSelf : IrAppBuilder<TSelf>
{
  private const string TelemetryBehaviorTypeName = "global::TimeWarp.Nuru.TelemetryBehavior";

  private string? VariableName;
  private string? Name;
  private string? Description;
  private string? AiPrompt;
  private bool HasHelp;
  private HelpModel? HelpOptions;
  private bool HasRepl;
  private ReplModel? ReplOptions;
  private bool HasConfiguration;
  private bool HasCheckUpdatesRoute;
  private McpRouteModel? McpRoute;
  private ServeRouteModel? ServeRoute;
  private LoggingConfiguration? LoggingConfiguration;
  private readonly List<RouteDefinition> Routes = [];
  private readonly List<BehaviorDefinition> Behaviors = [];
  private readonly List<ServiceDefinition> Services = [];
  private readonly Dictionary<string, List<InterceptSiteModel>> InterceptSitesByMethod = [];
  private readonly List<CustomConverterDefinition> CustomConverters = [];
  private bool IsBuilt;
  private BuildInterceptSite? BuildSite;
  private bool DiscoverEndpointsEnabled;
  private LocationInfo? DiscoverEndpointsLocation;
  private bool TelemetryEnabled;
  private TelemetryModel? TelemetryOptions;
  private bool CompletionEnabled;
  private bool MicrosoftDependencyInjectionEnabled;
  private bool DirectInvokeEnabled;
  private bool VerbatimRendererOutputEnabled;
  private bool ProblemRendererForErrorsEnabled;
  private string? ConfigureServicesBody;
  private readonly List<string> ExplicitEndpointTypes = [];
  private readonly List<ExtensionMethodCall> ExtensionMethods = [];
  private readonly List<string> FilterGroupTypeNames = [];
  private readonly List<HttpClientConfiguration> HttpClientConfigurations = [];

  public TSelf SetVariableName(string variableName)
  {
    VariableName = variableName;
    return (TSelf)this;
  }

  public TSelf WithName(string name)
  {
    Name = name;
    return (TSelf)this;
  }

  public TSelf WithDescription(string description)
  {
    Description = description;
    return (TSelf)this;
  }

  public TSelf WithAiPrompt(string aiPrompt)
  {
    AiPrompt = aiPrompt;
    return (TSelf)this;
  }

  public TSelf ConfigureHelp(HelpModel helpOptions)
  {
    HasHelp = true;
    HelpOptions = helpOptions;
    return (TSelf)this;
  }

  public TSelf AddRepl()
  {
    HasRepl = true;
    ReplOptions = ReplModel.Default;
    return (TSelf)this;
  }

  public TSelf AddRepl(ReplModel replOptions)
  {
    HasRepl = true;
    ReplOptions = replOptions;
    return (TSelf)this;
  }

  public TSelf AddConfiguration()
  {
    HasConfiguration = true;
    return (TSelf)this;
  }

  public TSelf SetLoggingConfiguration(LoggingConfiguration config)
  {
    LoggingConfiguration = config;
    return (TSelf)this;
  }

  public TSelf AddHttpClientConfiguration(HttpClientConfiguration config)
  {
    HttpClientConfigurations.Add(config);
    return (TSelf)this;
  }

  public TSelf AddCheckUpdatesRoute()
  {
    HasCheckUpdatesRoute = true;
    return (TSelf)this;
  }

  public TSelf AddMcpRoute(McpRouteModel mcpRoute)
  {
    McpRoute = mcpRoute;
    return (TSelf)this;
  }

  public TSelf AddServeRoute(ServeRouteModel serveRoute)
  {
    ServeRoute = serveRoute;
    return (TSelf)this;
  }

  public IrRouteBuilder<TSelf> Map(string pattern)
  {
    PatternParseResult parseResult = PatternStringExtractor.ExtractSegmentsWithErrors(pattern);
    return new IrRouteBuilder<TSelf>((TSelf)this, pattern, parseResult.Segments, RegisterRoute, isValid: parseResult.Success);
  }

  public IrGroupBuilder<TSelf> WithGroupPrefix(string prefix)
  {
    return new IrGroupBuilder<TSelf>((TSelf)this, prefix, RegisterRoute);
  }

  public TSelf DiscoverEndpoints(LocationInfo? callLocation = null)
  {
    DiscoverEndpointsEnabled = true;
    DiscoverEndpointsLocation ??= callLocation;
    return (TSelf)this;
  }

  public TSelf DiscoverEndpoints(ImmutableArray<string> groupTypeNames)
  {
    DiscoverEndpointsEnabled = true;
    FilterGroupTypeNames.AddRange(groupTypeNames);
    return (TSelf)this;
  }

  public TSelf MapEndpoint(string endpointTypeName)
  {
    ExplicitEndpointTypes.Add(endpointTypeName);
    return (TSelf)this;
  }

  public TSelf AddInterceptSite(string methodName, InterceptSiteModel site)
  {
    if (!InterceptSitesByMethod.TryGetValue(methodName, out List<InterceptSiteModel>? sites))
    {
      sites = [];
      InterceptSitesByMethod[methodName] = sites;
    }

    if (!sites.Contains(site))
      sites.Add(site);

    return (TSelf)this;
  }

  public TSelf Build(BuildInterceptSite? buildSite = null)
  {
    IsBuilt = true;
    BuildSite ??= buildSite;
    return (TSelf)this;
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
      HelpOptions: HelpOptions,
      HasRepl: HasRepl,
      ReplOptions: ReplOptions,
      HasConfiguration: HasConfiguration,
      HasCheckUpdatesRoute: HasCheckUpdatesRoute,
      Routes: [.. Routes],
      Behaviors: [.. EffectiveBehaviors()],
      Services: [.. Services],
      InterceptSitesByMethod: [.. InterceptSitesByMethod.Select(kvp => new InterceptSiteGroup(kvp.Key, [.. kvp.Value]))],
      UserUsings: [],
      CustomConverters: [.. CustomConverters],
      LoggingConfiguration: LoggingConfiguration,
      DiscoverEndpoints: DiscoverEndpointsEnabled,
      ExplicitEndpointTypes: [.. ExplicitEndpointTypes],
      HasTelemetry: TelemetryEnabled,
      TelemetryOptions: TelemetryOptions,
      HasCompletion: CompletionEnabled,
      UseMicrosoftDependencyInjection: MicrosoftDependencyInjectionEnabled,
      ConfigureServicesLambdaBody: ConfigureServicesBody,
      ExtensionMethods: [.. ExtensionMethods],
      HttpClientConfigurations: [.. HttpClientConfigurations],
      FilterGroupTypeNames: [.. FilterGroupTypeNames],
      UseDirectInvoke: DirectInvokeEnabled,
      VerbatimRendererOutput: VerbatimRendererOutputEnabled,
      ProblemRendererForErrors: ProblemRendererForErrorsEnabled,
      BuildSite: BuildSite,
      McpRoute: McpRoute,
      ServeRoute: ServeRoute,
      DiscoverEndpointsLocation: DiscoverEndpointsLocation);
  }

  private IEnumerable<BehaviorDefinition> EffectiveBehaviors()
  {
    TelemetryModel telemetry = TelemetryOptions ?? TelemetryModel.Default;
    bool addTelemetryBehavior = TelemetryEnabled
      && (telemetry.EnableTracing || telemetry.EnableMetrics)
      && !Behaviors.Exists(static b => b.FullTypeName == TelemetryBehaviorTypeName);

    return addTelemetryBehavior
      ? Behaviors.Prepend(BehaviorDefinition.ForAll(TelemetryBehaviorTypeName))
      : Behaviors;
  }

  private void RegisterRoute(RouteDefinition route) => Routes.Add(route);

  IIrRouteBuilder IIrRouteSource.Map(string pattern) => Map(pattern);
  IIrGroupBuilder IIrRouteSource.WithGroupPrefix(string prefix) => WithGroupPrefix(prefix);
  IIrAppBuilder IIrAppBuilder.SetVariableName(string variableName) => SetVariableName(variableName);
  IIrAppBuilder IIrAppBuilder.Build() => Build();
  IIrAppBuilder IIrAppBuilder.WithName(string name) => WithName(name);
  IIrAppBuilder IIrAppBuilder.WithDescription(string description) => WithDescription(description);
  IIrAppBuilder IIrAppBuilder.WithAiPrompt(string aiPrompt) => WithAiPrompt(aiPrompt);
  IIrAppBuilder IIrAppBuilder.ConfigureHelp(HelpModel helpOptions) => ConfigureHelp(helpOptions);
  IIrAppBuilder IIrAppBuilder.AddRepl() => AddRepl();
  IIrAppBuilder IIrAppBuilder.AddRepl(ReplModel replOptions) => AddRepl(replOptions);
  IIrAppBuilder IIrAppBuilder.AddConfiguration() => AddConfiguration();
  IIrAppBuilder IIrAppBuilder.SetLoggingConfiguration(LoggingConfiguration config) => SetLoggingConfiguration(config);
  IIrAppBuilder IIrAppBuilder.AddHttpClientConfiguration(HttpClientConfiguration config) => AddHttpClientConfiguration(config);
  IIrAppBuilder IIrAppBuilder.AddCheckUpdatesRoute() => AddCheckUpdatesRoute();
  IIrAppBuilder IIrAppBuilder.AddMcpRoute(McpRouteModel mcpRoute) => AddMcpRoute(mcpRoute);
  IIrAppBuilder IIrAppBuilder.AddServeRoute(ServeRouteModel serveRoute) => AddServeRoute(serveRoute);
  IIrAppBuilder IIrAppBuilder.AddBehavior(BehaviorDefinition behavior) => AddBehavior(behavior);
  IIrAppBuilder IIrAppBuilder.AddService(ServiceDefinition service) => AddService(service);
  IIrAppBuilder IIrAppBuilder.AddExtensionMethodCall(ExtensionMethodCall extensionMethod) => AddExtensionMethodCall(extensionMethod);
  IIrAppBuilder IIrAppBuilder.UseTerminal() => UseTerminal();
  IIrAppBuilder IIrAppBuilder.UseTelemetry() => UseTelemetry();
  IIrAppBuilder IIrAppBuilder.UseTelemetry(TelemetryModel telemetryOptions) => UseTelemetry(telemetryOptions);
  IIrAppBuilder IIrAppBuilder.UseMicrosoftDependencyInjection() => UseMicrosoftDependencyInjection();
  IIrAppBuilder IIrAppBuilder.UseDirectInvoke() => UseDirectInvoke();
  IIrAppBuilder IIrAppBuilder.UseVerbatimRendererOutput() => UseVerbatimRendererOutput();
  IIrAppBuilder IIrAppBuilder.UseProblemRendererForErrors() => UseProblemRendererForErrors();
  IIrAppBuilder IIrAppBuilder.SetConfigureServicesBody(string lambdaBody) => SetConfigureServicesBody(lambdaBody);
  IIrAppBuilder IIrAppBuilder.AddTypeConverter(CustomConverterDefinition converter) => AddTypeConverter(converter);
  IIrAppBuilder IIrAppBuilder.AddInterceptSite(string methodName, InterceptSiteModel site) => AddInterceptSite(methodName, site);
  IIrAppBuilder IIrAppBuilder.DiscoverEndpoints(LocationInfo? callLocation) => DiscoverEndpoints(callLocation);
  IIrAppBuilder IIrAppBuilder.DiscoverEndpoints(ImmutableArray<string> groupTypeNames) => DiscoverEndpoints(groupTypeNames);
  IIrAppBuilder IIrAppBuilder.MapEndpoint(string endpointTypeName) => MapEndpoint(endpointTypeName);
  IIrAppBuilder IIrAppBuilder.EnableCompletion() => EnableCompletion();
}

public sealed class IrAppBuilder : IrAppBuilder<IrAppBuilder> { }
