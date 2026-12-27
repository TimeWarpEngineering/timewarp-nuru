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
  private HelpModel? OptionsHelpModel;
  private bool HasRepl;
  private ReplModel? OptionsReplModel;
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

  public TSelf ConfigureHelp(HelpModel optionsHelpModel)
  {
    HasHelp = true;
    OptionsHelpModel = optionsHelpModel;
    return (TSelf)this;
  }

  public TSelf AddRepl()
  {
    HasRepl = true;
    OptionsReplModel = ReplModel.DefaultReplModel;
    return (TSelf)this;
  }

  public TSelf AddRepl(ReplModel optionsReplModel)
  {
    HasRepl = true;
    OptionsReplModel = optionsReplModel;
    return (TSelf)this;
  }

  public TSelf AddConfiguration()
  {
    HasConfiguration = true;
    return (TSelf)this;
  }

  public TSelf SetLoggingConfiguration(LoggingConfiguration loggingConfiguration)
  {
    LoggingConfiguration = loggingConfiguration;
    return (TSelf)this;
  }

  public TSelf AddHttpClientConfiguration(HttpClientConfiguration httpClientConfiguration)
  {
    HttpClientConfigurations.Add(httpClientConfiguration);
    return (TSelf)this;
  }

  public TSelf AddCheckUpdatesRoute()
  {
    HasCheckUpdatesRoute = true;
    return (TSelf)this;
  }

  public TSelf AddMcpRoute(McpRouteModel mcpRouteModel)
  {
    McpRouteModel = mcpRouteModel;
    return (TSelf)this;
  }

  public TSelf AddServeRoute(ServeRouteModel serveRouteModel)
  {
    ServeRouteModel = serveRouteModel;
    return (TSelf)this;
  }

  public IrRouteBuilder<TSelf> Map(string pattern)
  {
    PatternParseResult patternParseResult = PatternStringExtractor.ExtractSegmentsWithErrors(pattern);
    return new IrRouteBuilder<TSelf>((TSelf)this, pattern, patternParseResult.Segments, RegisterRoute, isValid: patternParseResult.Success);
  }

  public IrGroupBuilder<TSelf> WithGroupPrefix(string prefix)
  {
    return new IrGroupBuilder<TSelf>((TSelf)this, prefix, RegisterRoute);
  }

  public TSelf DiscoverEndpoints(LocationInfo? callLocationInfo = null)
  {
    DiscoverEndpointsEnabled = true;
    DiscoverEndpointsLocationInfo ??= callLocationInfo;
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

  public TSelf AddInterceptSite(string methodName, InterceptSiteModel interceptSiteModel)
  {
    if (!InterceptSitesByMethod.TryGetValue(methodName, out List<InterceptSiteModel>? sites))
    {
      sites = [];
      InterceptSitesByMethod[methodName] = sites;
    }

    if (!sites.Contains(interceptSiteModel))
      sites.Add(interceptSiteModel);

    return (TSelf)this;
  }

  public TSelf Build(BuildInterceptSite? buildInterceptSite = null)
  {
    IsBuilt = true;
    BuildInterceptSite ??= buildInterceptSite;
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
      OptionsHelpModel: OptionsHelpModel,
      HasRepl: HasRepl,
      OptionsReplModel: OptionsReplModel,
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

  private void RegisterRoute(RouteDefinition routeDefinition) => Routes.Add(routeDefinition);

  IIrRouteBuilder IIrRouteSource.Map(string pattern) => Map(pattern);
  IIrGroupBuilder IIrRouteSource.WithGroupPrefix(string prefix) => WithGroupPrefix(prefix);
  IIrAppBuilder IIrAppBuilder.SetVariableName(string variableName) => SetVariableName(variableName);
  IIrAppBuilder IIrAppBuilder.Build() => Build();
  IIrAppBuilder IIrAppBuilder.WithName(string name) => WithName(name);
  IIrAppBuilder IIrAppBuilder.WithDescription(string description) => WithDescription(description);
  IIrAppBuilder IIrAppBuilder.WithAiPrompt(string aiPrompt) => WithAiPrompt(aiPrompt);
  IIrAppBuilder IIrAppBuilder.ConfigureHelp(HelpModel optionsHelpModel) => ConfigureHelp(optionsHelpModel);
  IIrAppBuilder IIrAppBuilder.AddRepl() => AddRepl();
  IIrAppBuilder IIrAppBuilder.AddRepl(ReplModel optionsReplModel) => AddRepl(optionsReplModel);
  IIrAppBuilder IIrAppBuilder.AddConfiguration() => AddConfiguration();
  IIrAppBuilder IIrAppBuilder.SetLoggingConfiguration(LoggingConfiguration loggingConfiguration) => SetLoggingConfiguration(loggingConfiguration);
  IIrAppBuilder IIrAppBuilder.AddHttpClientConfiguration(HttpClientConfiguration httpClientConfiguration) => AddHttpClientConfiguration(httpClientConfiguration);
  IIrAppBuilder IIrAppBuilder.AddCheckUpdatesRoute() => AddCheckUpdatesRoute();
  IIrAppBuilder IIrAppBuilder.AddMcpRoute(McpRouteModel mcpRouteModel) => AddMcpRoute(mcpRouteModel);
  IIrAppBuilder IIrAppBuilder.AddServeRoute(ServeRouteModel serveRouteModel) => AddServeRoute(serveRouteModel);
  IIrAppBuilder IIrAppBuilder.AddBehavior(BehaviorDefinition behaviorDefinition) => AddBehavior(behaviorDefinition);
  IIrAppBuilder IIrAppBuilder.AddService(ServiceDefinition serviceDefinition) => AddService(serviceDefinition);
  IIrAppBuilder IIrAppBuilder.AddExtensionMethodCall(ExtensionMethodCall extensionMethodCall) => AddExtensionMethodCall(extensionMethodCall);
  IIrAppBuilder IIrAppBuilder.UseTerminal() => UseTerminal();
  IIrAppBuilder IIrAppBuilder.UseTelemetry() => UseTelemetry();
  IIrAppBuilder IIrAppBuilder.UseTelemetry(TelemetryModel optionsTelemetryModel) => UseTelemetry(optionsTelemetryModel);
  IIrAppBuilder IIrAppBuilder.UseMicrosoftDependencyInjection() => UseMicrosoftDependencyInjection();
  IIrAppBuilder IIrAppBuilder.UseDirectInvoke() => UseDirectInvoke();
  IIrAppBuilder IIrAppBuilder.UseVerbatimRendererOutput() => UseVerbatimRendererOutput();
  IIrAppBuilder IIrAppBuilder.UseProblemRendererForErrors() => UseProblemRendererForErrors();
  IIrAppBuilder IIrAppBuilder.AddConfigureServicesBody(string lambdaBody) => AddConfigureServicesBody(lambdaBody);
  IIrAppBuilder IIrAppBuilder.AddTypeConverter(CustomConverterDefinition customConverterDefinition) => AddTypeConverter(customConverterDefinition);
  IIrAppBuilder IIrAppBuilder.AddInterceptSite(string methodName, InterceptSiteModel interceptSiteModel) => AddInterceptSite(methodName, interceptSiteModel);
  IIrAppBuilder IIrAppBuilder.DiscoverEndpoints(LocationInfo? callLocationInfo) => DiscoverEndpoints(callLocationInfo);
  IIrAppBuilder IIrAppBuilder.DiscoverEndpoints(ImmutableArray<string> groupTypeNames) => DiscoverEndpoints(groupTypeNames);
  IIrAppBuilder IIrAppBuilder.MapEndpoint(string endpointTypeName) => MapEndpoint(endpointTypeName);
  IIrAppBuilder IIrAppBuilder.EnableCompletion() => EnableCompletion();
}

public sealed class IrAppBuilder : IrAppBuilder<IrAppBuilder> { }
