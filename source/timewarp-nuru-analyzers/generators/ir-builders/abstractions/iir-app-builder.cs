#region Purpose
// Marker interface for app-level IR builder with finalization capabilities.
#endregion

#region Design
// Only implemented by IrAppBuilder. Provides access to app-level operations
// that don't exist on group builders (Build, FinalizeModel, AddInterceptSite).
// - Build() must be called before FinalizeModel(); FinalizeModel() returns the completed AppModel.
// - Every configuration method returns this builder so calls chain.
// - AddExtensionMethodCall records service extension calls the generator cannot analyze, for the NURU052
//   warning.
// - SetConfigureServicesBody keeps the raw ConfigureServices lambda body; with
//   UseMicrosoftDependencyInjection the user's delegate is invoked at runtime instead of replaying the
//   extracted registrations.
// - DiscoverEndpoints(LocationInfo) takes the location of the DiscoverEndpoints() call so NURU_A003 can
//   report there; the ImmutableArray overload filters discovery by group types.
// - AddInterceptSite is keyed by method name (RunAsync or RunReplAsync).
// - UseTerminal is a no-op because the terminal is runtime only.
// - UseDirectInvoke invokes nested handlers directly instead of through TimeWarp.Mediator.
// - UseVerbatimRendererOutput writes renderer text with Write instead of WriteLine.
#endregion

namespace TimeWarp.Nuru.Generators;

public interface IIrAppBuilder : IIrRouteSource
{
  IIrAppBuilder SetVariableName(string variableName);

  IIrAppBuilder Build();

  IIrAppBuilder WithName(string name);

  IIrAppBuilder WithDescription(string description);

  IIrAppBuilder WithAiPrompt(string aiPrompt);

  IIrAppBuilder ConfigureHelp(HelpModel optionsHelpModel);

  IIrAppBuilder AddRepl();

  IIrAppBuilder AddRepl(ReplModel optionsReplModel);

  IIrAppBuilder AddConfiguration();

  IIrAppBuilder SetLoggingConfiguration(LoggingConfiguration loggingConfiguration);

  IIrAppBuilder AddHttpClientConfiguration(HttpClientConfiguration httpClientConfiguration);

  IIrAppBuilder AddCheckUpdatesRoute();

  IIrAppBuilder AddMcpRoute(McpRouteModel mcpRouteModel);

  IIrAppBuilder AddServeRoute(ServeRouteModel serveRouteModel);

  IIrAppBuilder AddBehavior(BehaviorDefinition behaviorDefinition);

  IIrAppBuilder AddService(ServiceDefinition serviceDefinition);

  IIrAppBuilder AddExtensionMethodCall(ExtensionMethodCall extensionMethodCall);

  IIrAppBuilder UseTerminal();

  IIrAppBuilder UseTelemetry();

  IIrAppBuilder UseTelemetry(TelemetryModel optionsTelemetryModel);

  IIrAppBuilder UseMicrosoftDependencyInjection();

  IIrAppBuilder UseDirectInvoke();

  IIrAppBuilder UseVerbatimRendererOutput();

  IIrAppBuilder UseProblemRendererForErrors();

  IIrAppBuilder SetConfigureServicesBody(string lambdaBody);

  IIrAppBuilder EnableCompletion();

  IIrAppBuilder AddTypeConverter(CustomConverterDefinition customConverterDefinition);

  IIrAppBuilder AddInterceptSite(string methodName, InterceptSiteModel interceptSiteModel);

  IIrAppBuilder DiscoverEndpoints(LocationInfo? callLocationInfo);

  IIrAppBuilder DiscoverEndpoints(ImmutableArray<string> groupTypeNames);

  IIrAppBuilder MapEndpoint(string endpointTypeName);

  AppModel FinalizeModel();
}
