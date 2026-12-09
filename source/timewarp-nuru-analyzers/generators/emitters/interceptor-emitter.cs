#region Purpose
// Main emitter that generates the RunAsync interceptor methods; the entry point coordinating all other emitters.
#endregion
#region Design
// Key design: Each app instance gets its own interceptor method with isolated routes.
// This ensures route patterns don't leak between different NuruApp instances.
// - Service infrastructure is emitted for source-gen DI and runtime DI apps alike, because apps in one
//   compilation can mix strategies (some use UseMicrosoftDependencyInjection, others do not).
// - Shared static state (service framework fields, behavior instances, the mediator container) is built for
//   whichever app runs, so it reads the running app's factory, set by EnsureServicesInitialized. Each app's
//   handlers log through its own factory, not the first app's.
// - Nested handlers get explicit constructor factories in every container that holds the generated mediator,
//   so CA1812 sees them instantiated.
// - A Build() interceptor is emitted once even when two app models share the site. RunAsync_Intercepted is
//   emitted only when the app has RunAsync intercept sites.
// - ExecuteRouteAsync is emitted when the app has routes or endpoints, a REPL, or RunAsync sites, and the
//   public bind and invoke entry points exist exactly when it does.
// - The cancellationToken parameter comes from the REPL's per-command linked CTS and doubles as the
//   declaration handler CancellationToken parameters bind to. fromRepl is true only for the REPL callback,
//   where `--json-args -` is rejected.
// - Each invocation starts with a clean problem status, except a render, which continues its call and keeps
//   the exit code the handler set.
// - The RouteForwarder fallback is attached only for an app whose Build() was not intercepted, so an app may
//   set RouteForwarder = null after Build() to run every route locally. A null CapabilitiesProvider means
//   Build() was not intercepted.
// - `--daemon` and `--no-daemon` choose between a running server and this process; they are removed before
//   routing so they work with every route and never reach the server.
// - LoggerFactory is static and must not be disposed after each command, because that would break REPL mode;
//   it is disposed at app shutdown via NuruApp.
// - The serve route and the forwarding client share the daemon options factory so both use the same socket.
// - The problem renderer and error-output flags are set by the Build() interceptor; ExecuteRouteAsync sets
//   them only for an app whose Build() was not intercepted.
// - Route indices (app routes, then endpoints) name the generated command classes and the JSON bind methods.
//   IOptions<T> constructor dependencies of endpoint handlers are collected for source-gen apps only, because
//   runtime DI apps run services.Configure<T>.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  public static string Emit(GeneratorModel model, EquatableArray<EnumInfo> enumInfo)
  {
    StringBuilder sb = new();

    IReadOnlyDictionary<string, ImmutableArray<string>> enumValues = EnumInfoExtractor.BuildLookup(enumInfo);

    EmitHeader(sb);
    EmitInterceptsLocationAttribute(sb);
    EmitNamespaceAndUsings(sb, model);
    EmitClassStart(sb);

    EmitCommandClasses(sb, model);

    IEnumerable<ServiceDefinition> sourceGenServices = model.Apps
      .Where(a => !a.UseMicrosoftDependencyInjection)
      .SelectMany(a => a.Services)
      .Where(s => !s.IsInternalType)
      .DistinctBy(s => s.ImplementationTypeName);
    IEnumerable<ServiceDefinition> runtimeDIServices = model.Apps
      .Where(a => a.UseMicrosoftDependencyInjection)
      .SelectMany(a => a.Services)
      .DistinctBy(s => s.ImplementationTypeName);

    ImmutableArray<HttpClientConfiguration> sourceGenHttpClients =
    [
      .. model.Apps
        .Where(app => !app.UseMicrosoftDependencyInjection && app.HasHttpClients)
        .SelectMany(app => app.HttpClientConfigurations)
        .DistinctBy(config => config.ServiceTypeName)
    ];
    string? currentAppLoggerFactory = model.Apps.Any(HasLoggerFactorySource) ? LoggerExpressions.CurrentAppFactory : null;
    ImmutableArray<BehaviorDefinition> allBehaviors = [.. model.AllBehaviors];
    ImmutableArray<ServiceDefinition> allServices = [.. model.AllServices];
    ImmutableArray<HandlerDefinition> handlerFactories = model.GeneratedMediatorNamespace is null
      ? []
      : CollectHandlerFactories(model);
    bool emitsMediatorContainer = model.SourceGenDIRequiresMediator || model.UsesMicrosoftDependencyInjection;
    if (handlerFactories.Length > 0 && emitsMediatorContainer)
      EmitHandlerFactoryHelper(sb);

    EmitServiceFields(sb, sourceGenServices, model.SourceGenDIRequiresMediator, model.GeneratedMediatorNamespace, currentAppLoggerFactory, sourceGenHttpClients, allBehaviors, allServices, handlerFactories, CollectEndpointOptionsBindings(model));

    if (model.UsesMicrosoftDependencyInjection)
    {
      EmitRuntimeDIInfrastructure(sb, model.Apps, model.GeneratedMediatorNamespace, handlerFactories);
    }

    EmitLoggingFactoryFields(sb, model);
    EmitHttpClientFields(sb, model);

    if (model.HasTelemetry)
    {
      bool enableTracing = model.Apps.Any(a => a.HasTelemetry && (a.TelemetryOptions?.EnableTracing ?? true));
      bool enableMetrics = model.Apps.Any(a => a.HasTelemetry && (a.TelemetryOptions?.EnableMetrics ?? true));
      TelemetryEmitter.EmitTelemetryFields(sb, enableTracing, enableMetrics);
    }

    BehaviorEmitter.EmitBehaviorFields(sb, allBehaviors, allServices, currentAppLoggerFactory);
    JsonArgsEmitter.EmitReadMethod(sb);

    HashSet<string> emittedBuildSites = [with(StringComparer.Ordinal)];
    for (int appIndex = 0; appIndex < model.Apps.Length; appIndex++)
    {
      AppModel app = model.Apps[appIndex];
      EmitBuildInterceptorMethod(sb, app, appIndex, model, emittedBuildSites);
      EmitAppInterceptorMethod(sb, app, appIndex, model, GetLoggerFactorySource(model, appIndex));
      EmitRunReplAsyncInterceptorMethod(sb, app, appIndex, model);
    }

    EmitClassEnd(sb, model, enumValues);

    return sb.ToString();
  }

  private static void EmitBuildInterceptorMethod(StringBuilder sb, AppModel app, int appIndex, GeneratorModel model, HashSet<string> emittedBuildSites)
  {
    if (app.BuildSite is not BuildInterceptSite buildSite || !emittedBuildSites.Add(buildSite.Site.AttributeSyntax))
      return;

    string methodSuffix = model.Apps.Length > 1 ? $"_{appIndex}" : "";

    sb.AppendLine($"  {buildSite.Site.AttributeSyntax}");
    sb.AppendLine($"  public static global::TimeWarp.Nuru.NuruApp Build_Intercepted{methodSuffix}_{emittedBuildSites.Count}(this {buildSite.ReceiverTypeName} builder)");
    sb.AppendLine("  {");
    sb.AppendLine("    global::TimeWarp.Nuru.NuruApp app = builder.Build();");
    sb.AppendLine($"    app.CapabilitiesProvider = GetCapabilities{methodSuffix};");
    if (EmitsExecuteRoute(app, model))
    {
      sb.AppendLine($"    app.JsonBinder = {JsonArgsEmitter.TryBindMethodName(methodSuffix)};");
      sb.AppendLine($"    app.InvocationExecutor = __InvokeJson{methodSuffix};");
      sb.AppendLine($"    app.RouteExecutor = __RunArgs{methodSuffix};");
      EmitProblemRendererAttach(sb, app, model, methodSuffix, fallback: false);
      if (app.ServeRoute is not null)
      {
        sb.AppendLine($"    app.RouteForwarder = new global::TimeWarp.Nuru.Daemon.NuruDaemonClient(__DaemonOptions{methodSuffix}());");
      }
    }

    sb.AppendLine("    return app;");
    sb.AppendLine("  }");
    sb.AppendLine();
  }

  private static void EmitAppInterceptorMethod(StringBuilder sb, AppModel app, int appIndex, GeneratorModel model, string? loggerFactoryFieldName)
  {
    string methodSuffix = model.Apps.Length > 1 ? $"_{appIndex}" : "";

    bool hasRunAsyncSites = app.InterceptSitesByMethod.TryGetSites("RunAsync", out EquatableArray<InterceptSiteModel> runAsyncSites);

    if (EmitsExecuteRoute(app, model))
    {
      EmitExecuteRouteAsyncMethod(sb, app, appIndex, model, methodSuffix, loggerFactoryFieldName);
    }

    if (!hasRunAsyncSites)
      return;

    foreach (InterceptSiteModel site in runAsyncSites)
    {
      sb.AppendLine($"  {site.AttributeSyntax}");
    }

    sb.AppendLine($"  public static async Task<int> RunAsync_Intercepted{methodSuffix}");
    sb.AppendLine("  (");
    sb.AppendLine("    this NuruApp app,");
    sb.AppendLine("    string[] args");
    sb.AppendLine("  )");
    sb.AppendLine("  {");

    if (app.HasTelemetry)
    {
      TelemetryEmitter.EmitTelemetrySetup(sb, app.TelemetryOptions ?? TelemetryModel.Default);
      sb.AppendLine("    try");
      sb.AppendLine("    {");
      sb.AppendLine($"      return await global::TimeWarp.Nuru.NuruApp.RunCliAsync(app, args, static (application, arguments, token) => ExecuteRouteAsync{methodSuffix}(application, arguments, token)).ConfigureAwait(false);");
      sb.AppendLine("    }");
      sb.AppendLine("    finally");
      sb.AppendLine("    {");
      TelemetryEmitter.EmitTelemetryFlush(sb);
      sb.AppendLine("    }");
    }
    else
    {
      sb.AppendLine($"    return await global::TimeWarp.Nuru.NuruApp.RunCliAsync(app, args, static (application, arguments, token) => ExecuteRouteAsync{methodSuffix}(application, arguments, token)).ConfigureAwait(false);");
    }

    sb.AppendLine("  }");
    sb.AppendLine();
  }

  private static bool EmitsExecuteRoute(AppModel app, GeneratorModel model) =>
    app.HasRoutes
    || app.HasRepl
    || app.InterceptSitesByMethod.TryGetSites("RunAsync", out _)
    || FilterEndpointsForApp(app, model.Endpoints).Length > 0;

  private static List<RouteDefinition> RoutesInIndexOrder(AppModel app, GeneratorModel model) =>
    [.. app.Routes.Concat(FilterEndpointsForApp(app, model.Endpoints))];

  private static ImmutableArray<ParameterBinding> CollectEndpointOptionsBindings(GeneratorModel model)
  {
    HashSet<string> seen = [with(StringComparer.Ordinal)];
    ImmutableArray<ParameterBinding>.Builder bindings = ImmutableArray.CreateBuilder<ParameterBinding>();
    foreach (AppModel app in model.Apps)
    {
      if (app.UseMicrosoftDependencyInjection)
        continue;

      foreach (RouteDefinition route in RoutesInIndexOrder(app, model))
      {
        if (route.Handler.ConstructorDependencies.IsDefaultOrEmpty)
          continue;

        foreach (ParameterBinding dependency in route.Handler.ConstructorDependencies)
        {
          if (!ServiceResolverEmitter.TryDescribeBoundOptions(dependency, out _, out _))
            continue;
          if (!seen.Add(dependency.ParameterTypeName))
            continue;

          bindings.Add(dependency);
        }
      }
    }

    return bindings.ToImmutable();
  }

  private static void EmitExecuteRouteAsyncMethod(StringBuilder sb, AppModel app, int appIndex, GeneratorModel model, string methodSuffix, string? loggerFactoryFieldName)
  {
    sb.AppendLine($"  private static async Task<int> ExecuteRouteAsync{methodSuffix}");
    sb.AppendLine("  (");
    sb.AppendLine("    NuruApp app,");
    sb.AppendLine("    string[] args,");
    sb.AppendLine("    global::System.Threading.CancellationToken cancellationToken = default,");
    sb.AppendLine("    bool fromRepl = false,");
    sb.AppendLine("    global::TimeWarp.Nuru.NuruInvocation? __invocation = null");
    sb.AppendLine("  )");
    sb.AppendLine("  {");
    sb.AppendLine("    if (__invocation?.RenderTerminal is null)");
    sb.AppendLine("      global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode = 0;");
    if (app.ServeRoute is not null)
    {
      sb.AppendLine("    if (app.CapabilitiesProvider is null)");
      sb.AppendLine($"      app.RouteForwarder ??= new global::TimeWarp.Nuru.Daemon.NuruDaemonClient(__DaemonOptions{methodSuffix}());");
    }

    EmitProblemRendererAttach(sb, app, model, methodSuffix, fallback: true);
    sb.AppendLine($"    app.CapabilitiesProvider ??= GetCapabilities{methodSuffix};");
    sb.AppendLine($"    app.JsonBinder ??= {JsonArgsEmitter.TryBindMethodName(methodSuffix)};");
    sb.AppendLine($"    app.InvocationExecutor ??= __InvokeJson{methodSuffix};");
    sb.AppendLine($"    app.RouteExecutor ??= __RunArgs{methodSuffix};");

    if (app.ServeRoute is not null)
    {
      sb.AppendLine("    global::TimeWarp.Nuru.NuruForwardMode __forwardMode = global::TimeWarp.Nuru.NuruForwardMode.Auto;");
      sb.AppendLine("    if (__invocation is null && !fromRepl)");
      sb.AppendLine("      args = global::TimeWarp.Nuru.NuruForwarding.PeelFlags(args, out __forwardMode);");
    }

    if (app.HasCompletion || app.HasRepl)
    {
      sb.AppendLine($"    app.ShellCompletionProvider ??= __shellCompletionProvider{methodSuffix};");
      sb.AppendLine("    app.ConfigureCompletionRegistry();");
      sb.AppendLine();
    }

    StringBuilder deferred = new();
    EmitMethodBody(sb, deferred, app, appIndex, model, loggerFactoryFieldName);

    sb.AppendLine("  }");
    sb.AppendLine();
    sb.Append(deferred);

    JsonArgsEmitter.EmitBindMethods(sb, RoutesInIndexOrder(app, model), app, methodSuffix);
    sb.AppendLine($"  private static global::System.Threading.Tasks.Task<int> __InvokeJson{methodSuffix}(NuruApp app, global::TimeWarp.Nuru.NuruInvocation invocation, global::System.Threading.CancellationToken cancellationToken) =>");
    sb.AppendLine($"    ExecuteRouteAsync{methodSuffix}(app, [], cancellationToken, fromRepl: false, __invocation: invocation);");
    sb.AppendLine();
    sb.AppendLine($"  private static global::System.Threading.Tasks.Task<int> __RunArgs{methodSuffix}(NuruApp app, string[] args, global::System.Threading.CancellationToken cancellationToken) =>");
    sb.AppendLine($"    ExecuteRouteAsync{methodSuffix}(app, args, cancellationToken);");
    sb.AppendLine();

    if (HandlerInvokerEmitter.HasProblemRenderer(app, model.ProblemRendererTypeName))
      HandlerInvokerEmitter.EmitProblemRendererMethod(sb, app, methodSuffix, model.ProblemRendererTypeName);

    if (app.ServeRoute is ServeRouteModel serveRoute)
    {
      EmitDaemonOptionsMethod(sb, serveRoute, methodSuffix);
    }
  }

  private static void EmitProblemRendererAttach(StringBuilder sb, AppModel app, GeneratorModel model, string methodSuffix, bool fallback)
  {
    List<string> assignments = [];
    if (HandlerInvokerEmitter.HasProblemRenderer(app, model.ProblemRendererTypeName))
      assignments.Add($"app.ProblemRenderer = __RenderProblem{methodSuffix};");
    if (app.ProblemRendererForErrors)
      assignments.Add("app.ProblemRendererForErrors = true;");
    if (app.VerbatimRendererOutput)
      assignments.Add("app.VerbatimRendererOutput = true;");
    if (assignments.Count == 0)
      return;

    if (!fallback)
    {
      foreach (string assignment in assignments)
        sb.AppendLine($"    {assignment}");
      return;
    }

    sb.AppendLine("    if (app.CapabilitiesProvider is null)");
    sb.AppendLine("    {");
    foreach (string assignment in assignments)
      sb.AppendLine($"      {assignment}");
    sb.AppendLine("    }");
  }

  private static void EmitDaemonOptionsMethod(StringBuilder sb, ServeRouteModel serveRoute, string methodSuffix)
  {
    string socketPath = serveRoute.SocketPath is null
      ? "null"
      : $"\"{EmitterStringUtils.EscapeForStringLiteral(serveRoute.SocketPath)}\"";

    sb.AppendLine($"  private static global::TimeWarp.Nuru.Daemon.NuruDaemonOptions __DaemonOptions{methodSuffix}() => new()");
    sb.AppendLine("  {");
    sb.AppendLine($"    SocketPath = {socketPath},");
    sb.AppendLine($"    IdleTimeout = global::System.TimeSpan.FromSeconds({serveRoute.IdleTimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}),");
    sb.AppendLine($"    AutoStart = {(serveRoute.AutoStart ? "true" : "false")},");
    sb.AppendLine($"    ExclusiveCalls = {(serveRoute.ExclusiveCalls ? "true" : "false")}");
    sb.AppendLine("  };");
    sb.AppendLine();
  }

  private static void EmitRunReplAsyncInterceptorMethod(StringBuilder sb, AppModel app, int appIndex, GeneratorModel model)
  {
    if (!app.InterceptSitesByMethod.TryGetSites("RunReplAsync", out EquatableArray<InterceptSiteModel> replSites))
      return;

    if (!app.HasRepl)
      return;

    string methodSuffix = model.Apps.Length > 1 ? $"_{appIndex}" : "";

    foreach (InterceptSiteModel site in replSites)
    {
      sb.AppendLine($"  {site.AttributeSyntax}");
    }

    sb.AppendLine($"  public static async global::System.Threading.Tasks.Task<int> RunReplAsync_Intercepted{methodSuffix}");
    sb.AppendLine("  (");
    sb.AppendLine("    this NuruApp app,");
    sb.AppendLine("    global::System.Threading.CancellationToken cancellationToken = default");
    sb.AppendLine("  )");
    sb.AppendLine("  {");
    sb.AppendLine($"    return await RunReplAsync{methodSuffix}(app, cancellationToken).ConfigureAwait(false);");
    sb.AppendLine("  }");
    sb.AppendLine();
  }
}
