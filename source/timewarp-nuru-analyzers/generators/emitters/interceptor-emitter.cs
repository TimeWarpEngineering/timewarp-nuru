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
  public static string Emit(GeneratorModel generatorModel, EquatableArray<EnumInfo> enumInfoEquatableArray)
  {
    StringBuilder stringBuilder = new();

    IReadOnlyDictionary<string, ImmutableArray<string>> enumValues = EnumInfoExtractor.BuildLookup(enumInfoEquatableArray);

    EmitHeader(stringBuilder);
    EmitInterceptsLocationAttribute(stringBuilder);
    EmitNamespaceAndUsings(stringBuilder, generatorModel);
    EmitClassStart(stringBuilder);

    EmitCommandClasses(stringBuilder, generatorModel);

    IEnumerable<ServiceDefinition> sourceGenServices = generatorModel.AppsEquatableArray
      .Where(appModel => !appModel.UseMicrosoftDependencyInjection)
      .SelectMany(appModel => appModel.ServicesEquatableArray)
      .Where(serviceDefinition => !serviceDefinition.IsInternalType)
      .DistinctBy(serviceDefinition => serviceDefinition.ImplementationTypeName);
    IEnumerable<ServiceDefinition> runtimeDIServices = generatorModel.AppsEquatableArray
      .Where(appModel => appModel.UseMicrosoftDependencyInjection)
      .SelectMany(appModel => appModel.ServicesEquatableArray)
      .DistinctBy(serviceDefinition => serviceDefinition.ImplementationTypeName);

    ImmutableArray<HttpClientConfiguration> sourceGenHttpClients =
    [
      .. generatorModel.AppsEquatableArray
        .Where(appModel => !appModel.UseMicrosoftDependencyInjection && appModel.HasHttpClients)
        .SelectMany(appModel => appModel.HttpClientConfigurationsEquatableArray)
        .DistinctBy(httpClientConfiguration => httpClientConfiguration.ServiceTypeName)
    ];
    string? currentAppLoggerFactory = generatorModel.AppsEquatableArray.Any(HasLoggerFactorySource) ? LoggerExpressions.CurrentAppFactory : null;
    ImmutableArray<BehaviorDefinition> allBehaviors = [.. generatorModel.AllBehaviors];
    ImmutableArray<ServiceDefinition> allServices = [.. generatorModel.AllServices];
    ImmutableArray<HandlerDefinition> handlerFactories = generatorModel.GeneratedMediatorNamespace is null
      ? []
      : CollectHandlerFactories(generatorModel);
    bool emitsMediatorContainer = generatorModel.SourceGenDIRequiresMediator || generatorModel.UsesMicrosoftDependencyInjection;
    if (handlerFactories.Length > 0 && emitsMediatorContainer)
      EmitHandlerFactoryHelper(stringBuilder);

    EmitServiceFields(stringBuilder, sourceGenServices, generatorModel.SourceGenDIRequiresMediator, generatorModel.GeneratedMediatorNamespace, currentAppLoggerFactory, sourceGenHttpClients, allBehaviors, allServices, handlerFactories, CollectEndpointOptionsBindings(generatorModel));

    if (generatorModel.UsesMicrosoftDependencyInjection)
    {
      EmitRuntimeDIInfrastructure(stringBuilder, generatorModel.AppsEquatableArray, generatorModel.GeneratedMediatorNamespace, handlerFactories);
    }

    EmitLoggingFactoryFields(stringBuilder, generatorModel);
    EmitHttpClientFields(stringBuilder, generatorModel);

    if (generatorModel.HasTelemetry)
    {
      bool enableTracing = generatorModel.AppsEquatableArray.Any(appModel => appModel.HasTelemetry && (appModel.OptionsTelemetryModel?.EnableTracing ?? true));
      bool enableMetrics = generatorModel.AppsEquatableArray.Any(appModel => appModel.HasTelemetry && (appModel.OptionsTelemetryModel?.EnableMetrics ?? true));
      TelemetryEmitter.EmitTelemetryFields(stringBuilder, enableTracing, enableMetrics);
    }

    BehaviorEmitter.EmitBehaviorFields(stringBuilder, allBehaviors, allServices, currentAppLoggerFactory);
    JsonArgsEmitter.EmitReadMethod(stringBuilder);

    HashSet<string> emittedBuildSites = [with(StringComparer.Ordinal)];
    for (int appIndex = 0; appIndex < generatorModel.AppsEquatableArray.Length; appIndex++)
    {
      AppModel appModel = generatorModel.AppsEquatableArray[appIndex];
      EmitBuildInterceptorMethod(stringBuilder, appModel, appIndex, generatorModel, emittedBuildSites);
      EmitAppInterceptorMethod(stringBuilder, appModel, appIndex, generatorModel, GetLoggerFactorySource(generatorModel, appIndex));
      EmitRunReplAsyncInterceptorMethod(stringBuilder, appModel, appIndex, generatorModel);
    }

    EmitClassEnd(stringBuilder, generatorModel, enumValues);

    return stringBuilder.ToString();
  }

  private static void EmitBuildInterceptorMethod(StringBuilder stringBuilder, AppModel appModel, int appIndex, GeneratorModel generatorModel, HashSet<string> emittedBuildSites)
  {
    if (appModel.BuildInterceptSite is not BuildInterceptSite buildInterceptSite || !emittedBuildSites.Add(buildInterceptSite.InterceptSiteModel.AttributeSyntax))
      return;

    string methodSuffix = generatorModel.AppsEquatableArray.Length > 1 ? $"_{appIndex}" : "";

    stringBuilder.AppendLine($"  {buildInterceptSite.InterceptSiteModel.AttributeSyntax}");
    stringBuilder.AppendLine($"  public static global::TimeWarp.Nuru.NuruApp Build_Intercepted{methodSuffix}_{emittedBuildSites.Count}(this {buildInterceptSite.ReceiverTypeName} builder)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.NuruApp app = builder.Build();");
    stringBuilder.AppendLine($"    app.CapabilitiesProvider = GetCapabilities{methodSuffix};");
    if (EmitsExecuteRoute(appModel, generatorModel))
    {
      stringBuilder.AppendLine($"    app.NuruJsonBinder = {JsonArgsEmitter.TryBindMethodName(methodSuffix)};");
      stringBuilder.AppendLine($"    app.InvocationExecutor = __InvokeJson{methodSuffix};");
      stringBuilder.AppendLine($"    app.RouteExecutor = __RunArgs{methodSuffix};");
      EmitProblemRendererAttach(stringBuilder, appModel, generatorModel, methodSuffix, fallback: false);
      if (appModel.ServeRouteModel is not null)
      {
        stringBuilder.AppendLine($"    app.NuruRouteForwarder = new global::TimeWarp.Nuru.Daemon.NuruDaemonClient(__DaemonOptions{methodSuffix}());");
      }
    }

    stringBuilder.AppendLine("    return app;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitAppInterceptorMethod(StringBuilder stringBuilder, AppModel appModel, int appIndex, GeneratorModel generatorModel, string? loggerFactoryFieldName)
  {
    string methodSuffix = generatorModel.AppsEquatableArray.Length > 1 ? $"_{appIndex}" : "";

    bool hasRunAsyncSites = appModel.InterceptSitesByMethodEquatableArray.TryGetSites("RunAsync", out EquatableArray<InterceptSiteModel> runAsyncSitesEquatableArray);

    if (EmitsExecuteRoute(appModel, generatorModel))
    {
      EmitExecuteRouteAsyncMethod(stringBuilder, appModel, appIndex, generatorModel, methodSuffix, loggerFactoryFieldName);
    }

    if (!hasRunAsyncSites)
      return;

    foreach (InterceptSiteModel interceptSiteModel in runAsyncSitesEquatableArray)
    {
      stringBuilder.AppendLine($"  {interceptSiteModel.AttributeSyntax}");
    }

    stringBuilder.AppendLine($"  public static async Task<int> RunAsync_Intercepted{methodSuffix}");
    stringBuilder.AppendLine("  (");
    stringBuilder.AppendLine("    this NuruApp app,");
    stringBuilder.AppendLine("    string[] args");
    stringBuilder.AppendLine("  )");
    stringBuilder.AppendLine("  {");

    if (appModel.HasTelemetry)
    {
      TelemetryEmitter.EmitTelemetrySetup(stringBuilder, appModel.OptionsTelemetryModel ?? TelemetryModel.DefaultTelemetryModel);
      stringBuilder.AppendLine("    try");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.NuruApp.RunCliAsync(app, args, static (application, arguments, token) => ExecuteRouteAsync{methodSuffix}(application, arguments, token)).ConfigureAwait(false);");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine("    finally");
      stringBuilder.AppendLine("    {");
      TelemetryEmitter.EmitTelemetryFlush(stringBuilder);
      stringBuilder.AppendLine("    }");
    }
    else
    {
      stringBuilder.AppendLine($"    return await global::TimeWarp.Nuru.NuruApp.RunCliAsync(app, args, static (application, arguments, token) => ExecuteRouteAsync{methodSuffix}(application, arguments, token)).ConfigureAwait(false);");
    }

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static bool EmitsExecuteRoute(AppModel appModel, GeneratorModel generatorModel) =>
    appModel.HasRoutes
    || appModel.HasRepl
    || appModel.InterceptSitesByMethodEquatableArray.TryGetSites("RunAsync", out _)
    || FilterEndpointsForApp(appModel, generatorModel.EndpointsEquatableArray).Length > 0;

  private static List<RouteDefinition> RoutesInIndexOrder(AppModel appModel, GeneratorModel generatorModel) =>
    [.. appModel.RoutesEquatableArray.Concat(FilterEndpointsForApp(appModel, generatorModel.EndpointsEquatableArray))];

  private static ImmutableArray<ParameterBinding> CollectEndpointOptionsBindings(GeneratorModel generatorModel)
  {
    HashSet<string> seen = [with(StringComparer.Ordinal)];
    ImmutableArray<ParameterBinding>.Builder bindingsBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();
    foreach (AppModel appModel in generatorModel.AppsEquatableArray)
    {
      if (appModel.UseMicrosoftDependencyInjection)
        continue;

      foreach (RouteDefinition routeDefinition in RoutesInIndexOrder(appModel, generatorModel))
      {
        if (routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray.IsDefaultOrEmpty)
          continue;

        foreach (ParameterBinding dependencyParameterBinding in routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray)
        {
          if (!ServiceResolverEmitter.TryDescribeBoundOptions(dependencyParameterBinding, out _, out _))
            continue;
          if (!seen.Add(dependencyParameterBinding.ParameterTypeName))
            continue;

          bindingsBuilder.Add(dependencyParameterBinding);
        }
      }
    }

    return bindingsBuilder.ToImmutable();
  }

  private static void EmitExecuteRouteAsyncMethod(StringBuilder stringBuilder, AppModel appModel, int appIndex, GeneratorModel generatorModel, string methodSuffix, string? loggerFactoryFieldName)
  {
    stringBuilder.AppendLine($"  private static async Task<int> ExecuteRouteAsync{methodSuffix}");
    stringBuilder.AppendLine("  (");
    stringBuilder.AppendLine("    NuruApp app,");
    stringBuilder.AppendLine("    string[] args,");
    stringBuilder.AppendLine("    global::System.Threading.CancellationToken cancellationToken = default,");
    stringBuilder.AppendLine("    bool fromRepl = false,");
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.NuruInvocation? __invocation = null");
    stringBuilder.AppendLine("  )");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (__invocation?.RenderTerminal is null)");
    stringBuilder.AppendLine("      global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode = 0;");
    if (appModel.ServeRouteModel is not null)
    {
      stringBuilder.AppendLine("    if (app.CapabilitiesProvider is null)");
      stringBuilder.AppendLine($"      app.NuruRouteForwarder ??= new global::TimeWarp.Nuru.Daemon.NuruDaemonClient(__DaemonOptions{methodSuffix}());");
    }

    EmitProblemRendererAttach(stringBuilder, appModel, generatorModel, methodSuffix, fallback: true);
    stringBuilder.AppendLine($"    app.CapabilitiesProvider ??= GetCapabilities{methodSuffix};");
    stringBuilder.AppendLine($"    app.NuruJsonBinder ??= {JsonArgsEmitter.TryBindMethodName(methodSuffix)};");
    stringBuilder.AppendLine($"    app.InvocationExecutor ??= __InvokeJson{methodSuffix};");
    stringBuilder.AppendLine($"    app.RouteExecutor ??= __RunArgs{methodSuffix};");

    if (appModel.ServeRouteModel is not null)
    {
      stringBuilder.AppendLine("    global::TimeWarp.Nuru.NuruForwardMode __forwardMode = global::TimeWarp.Nuru.NuruForwardMode.Auto;");
      stringBuilder.AppendLine("    if (__invocation is null && !fromRepl)");
      stringBuilder.AppendLine("      args = global::TimeWarp.Nuru.NuruForwarding.PeelFlags(args, out __forwardMode);");
    }

    if (appModel.HasCompletion || appModel.HasRepl)
    {
      stringBuilder.AppendLine($"    app.ShellCompletionProvider ??= __shellCompletionProvider{methodSuffix};");
      stringBuilder.AppendLine("    app.ConfigureCompletionRegistry();");
      stringBuilder.AppendLine();
    }

    StringBuilder deferredStringBuilder = new();
    EmitMethodBody(stringBuilder, deferredStringBuilder, appModel, appIndex, generatorModel, loggerFactoryFieldName);

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.Append(deferredStringBuilder);

    JsonArgsEmitter.EmitBindMethods(stringBuilder, RoutesInIndexOrder(appModel, generatorModel), appModel, methodSuffix);
    stringBuilder.AppendLine($"  private static global::System.Threading.Tasks.Task<int> __InvokeJson{methodSuffix}(NuruApp app, global::TimeWarp.Nuru.NuruInvocation invocation, global::System.Threading.CancellationToken cancellationToken) =>");
    stringBuilder.AppendLine($"    ExecuteRouteAsync{methodSuffix}(app, [], cancellationToken, fromRepl: false, __invocation: invocation);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static global::System.Threading.Tasks.Task<int> __RunArgs{methodSuffix}(NuruApp app, string[] args, global::System.Threading.CancellationToken cancellationToken) =>");
    stringBuilder.AppendLine($"    ExecuteRouteAsync{methodSuffix}(app, args, cancellationToken);");
    stringBuilder.AppendLine();

    if (HandlerInvokerEmitter.HasProblemRenderer(appModel, generatorModel.ProblemRendererTypeName))
      HandlerInvokerEmitter.EmitProblemRendererMethod(stringBuilder, appModel, methodSuffix, generatorModel.ProblemRendererTypeName);

    if (appModel.ServeRouteModel is ServeRouteModel serveRouteModel)
    {
      EmitDaemonOptionsMethod(stringBuilder, serveRouteModel, methodSuffix);
    }
  }

  private static void EmitProblemRendererAttach(StringBuilder stringBuilder, AppModel appModel, GeneratorModel generatorModel, string methodSuffix, bool fallback)
  {
    List<string> assignments = [];
    if (HandlerInvokerEmitter.HasProblemRenderer(appModel, generatorModel.ProblemRendererTypeName))
      assignments.Add($"app.ProblemRenderer = __RenderProblem{methodSuffix};");
    if (appModel.ProblemRendererForErrors)
      assignments.Add("app.ProblemRendererForErrors = true;");
    if (appModel.VerbatimRendererOutput)
      assignments.Add("app.VerbatimRendererOutput = true;");
    if (assignments.Count == 0)
      return;

    if (!fallback)
    {
      foreach (string assignment in assignments)
        stringBuilder.AppendLine($"    {assignment}");
      return;
    }

    stringBuilder.AppendLine("    if (app.CapabilitiesProvider is null)");
    stringBuilder.AppendLine("    {");
    foreach (string assignment in assignments)
      stringBuilder.AppendLine($"      {assignment}");
    stringBuilder.AppendLine("    }");
  }

  private static void EmitDaemonOptionsMethod(StringBuilder stringBuilder, ServeRouteModel serveRouteModel, string methodSuffix)
  {
    string socketPath = serveRouteModel.SocketPath is null
      ? "null"
      : $"\"{EmitterStringUtils.EscapeForStringLiteral(serveRouteModel.SocketPath)}\"";

    stringBuilder.AppendLine($"  private static global::TimeWarp.Nuru.Daemon.NuruDaemonOptions __DaemonOptions{methodSuffix}() => new()");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine($"    SocketPath = {socketPath},");
    stringBuilder.AppendLine($"    IdleTimeout = global::System.TimeSpan.FromSeconds({serveRouteModel.IdleTimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}),");
    stringBuilder.AppendLine($"    AutoStart = {(serveRouteModel.AutoStart ? "true" : "false")},");
    stringBuilder.AppendLine($"    ExclusiveCalls = {(serveRouteModel.ExclusiveCalls ? "true" : "false")}");
    stringBuilder.AppendLine("  };");
    stringBuilder.AppendLine();
  }

  private static void EmitRunReplAsyncInterceptorMethod(StringBuilder stringBuilder, AppModel appModel, int appIndex, GeneratorModel generatorModel)
  {
    if (!appModel.InterceptSitesByMethodEquatableArray.TryGetSites("RunReplAsync", out EquatableArray<InterceptSiteModel> replSitesEquatableArray))
      return;

    if (!appModel.HasRepl)
      return;

    string methodSuffix = generatorModel.AppsEquatableArray.Length > 1 ? $"_{appIndex}" : "";

    foreach (InterceptSiteModel interceptSiteModel in replSitesEquatableArray)
    {
      stringBuilder.AppendLine($"  {interceptSiteModel.AttributeSyntax}");
    }

    stringBuilder.AppendLine($"  public static async global::System.Threading.Tasks.Task<int> RunReplAsync_Intercepted{methodSuffix}");
    stringBuilder.AppendLine("  (");
    stringBuilder.AppendLine("    this NuruApp app,");
    stringBuilder.AppendLine("    global::System.Threading.CancellationToken cancellationToken = default");
    stringBuilder.AppendLine("  )");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine($"    return await RunReplAsync{methodSuffix}(app, cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }
}
