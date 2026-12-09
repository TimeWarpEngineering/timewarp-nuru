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

  IIrAppBuilder ConfigureHelp(HelpModel helpOptions);

  IIrAppBuilder AddRepl();

  IIrAppBuilder AddRepl(ReplModel replOptions);

  IIrAppBuilder AddConfiguration();

  IIrAppBuilder SetLoggingConfiguration(LoggingConfiguration config);

  IIrAppBuilder AddHttpClientConfiguration(HttpClientConfiguration config);

  IIrAppBuilder AddCheckUpdatesRoute();

  IIrAppBuilder AddMcpRoute(McpRouteModel mcpRoute);

  IIrAppBuilder AddServeRoute(ServeRouteModel serveRoute);

  IIrAppBuilder AddBehavior(BehaviorDefinition behavior);

  IIrAppBuilder AddService(ServiceDefinition service);

  IIrAppBuilder AddExtensionMethodCall(ExtensionMethodCall extensionMethod);

  IIrAppBuilder UseTerminal();

  IIrAppBuilder UseTelemetry();

  IIrAppBuilder UseTelemetry(TelemetryModel telemetryOptions);

  IIrAppBuilder UseMicrosoftDependencyInjection();

  IIrAppBuilder UseDirectInvoke();

  IIrAppBuilder UseVerbatimRendererOutput();

  IIrAppBuilder UseProblemRendererForErrors();

  IIrAppBuilder SetConfigureServicesBody(string lambdaBody);

  IIrAppBuilder EnableCompletion();

  IIrAppBuilder AddTypeConverter(CustomConverterDefinition converter);

  IIrAppBuilder AddInterceptSite(string methodName, InterceptSiteModel site);

  IIrAppBuilder DiscoverEndpoints(LocationInfo? callLocation);

  IIrAppBuilder DiscoverEndpoints(ImmutableArray<string> groupTypeNames);

  IIrAppBuilder MapEndpoint(string endpointTypeName);

  AppModel FinalizeModel();
}
