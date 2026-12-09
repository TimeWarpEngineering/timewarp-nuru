#region Purpose
// InterceptorEmitter partial: route dispatch method body, exclusive gates and endpoint filtering.
#endregion

#region Design
// - `--json-args` is peeled before the command scope so the REPL host check sees routeArgs (config args
//   stripped), including AutoStartWhenEmpty on an empty route.
// - A call in a NuruCallContext (daemon, MCP host) is isolated: its own __NuruCall, scoped like a REPL
//   command (Scoped per call), with its session and command instances disposed when it returns. The REPL host
//   must not open a command scope; nested commands open their own, and `await using` disposes that scope on
//   every later return.
// - Only this app's routes (plus filtered endpoints) feed the route index lookup. Using model.AllRoutes would
//   cause route index collisions between apps.
// - EmitPrepare reads long options so a declared `--name=value` is not taken as configuration. Full
//   configuration sources are built after EmitPrepare when AddConfiguration() ran or a handler takes
//   configuration, because AddCommandLine reads only the overrides the route filter dropped. Otherwise a
//   blank root is built, and only when generated code reads it; a container (generated mediator or runtime
//   DI) can hand IConfiguration to any type, so it always gets one.
// - Services are built when a handler or behavior first reads them, not at dispatch start.
// - Emission order in the body: `--interactive` check, then group-level and shared-prefix help, then user
//   routes in specificity order (highest first), then built-ins, then the no-match fallback. Interactive must
//   precede user routes so catch-all routes cannot intercept it; user routes precede built-ins so users can
//   override `--help` and `--version`.
// - Shared-prefix help runs before group-summary help so those routes win when the group prefix is the whole
//   literal prefix (an empty subcommand together with `{env}`).
// - A request bound by NuruApp.TryBind runs after services and the command scope. JSON selection returns;
//   calls without `--json-args` leave __jsonDoc null and fall through. Both run in class-level methods so a
//   plain argv run JIT-compiles neither. ExecuteRouteAsync still names JsonDocument, so the split does not
//   keep System.Text.Json from loading.
// - EmitDeferredDispatchMethod parameters are the ExecuteRouteAsync locals handler and binding code read;
//   `configuration` is null when the app reads none. Every path in the body returns or throws, and AsyncLocal
//   state the caller set flows in.
// - Route matchers record an option-shaped token no route declares so the no-match fallback can name it.
// - The blank configuration root costs about 1 ms on a cold JIT start (it loads
//   Microsoft.Extensions.Configuration), so it is inserted only when emitted code reads `configuration`. The
//   scan is conservative: a comment or string containing the word keeps the root.
// - An [Exclusive] route takes the app's exclusive gate before behaviors and the handler; the lease is a
//   no-op without a call context. With openBlock the lease opens a block closed by EmitExclusiveGateEnd,
//   because argv matching jumps past the dispatch with `goto`, which C# forbids across a using declaration in
//   the same block (CS8648).
// - A route whose handler was not visible at build time, or a visible non-nested handler with no generated
//   mediator, exits 1 before any INuruBehavior lambda opens. TimeWarp.Mediator dispatches only handlers in
//   its compile-time graph (this compilation plus public types in referenced assemblies, the same set Nuru's
//   visibility scan covers), so nothing can be probed at run time. Built-ins and other routes run first.
// - Endpoint filter priority: FilterGroupTypeNames (DiscoverEndpoints(typeof(...))) is checked before plain
//   DiscoverEndpoints because both set DiscoverEndpoints=true; then explicit Map<T>() calls; then unfiltered
//   DiscoverEndpoints includes all. A referenced endpoint found only through Map<T>() belongs to the app that
//   maps it. With no discovery mode no endpoints are included, for test isolation.
// - Group prefix stripping: the type hierarchy is root-to-leaf, so prefixes are sliced by the matched index
//   and kept from there on; a root group match (index 0) also strips the first prefix segment, which allows
//   subset editions from root groups. Ungrouped endpoints never match group filters.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  private static void EmitMethodBody(StringBuilder sb, StringBuilder deferred, AppModel app, int appIndex, GeneratorModel model, string? loggerFactoryFieldName)
  {
    sb.AppendLine("    bool __isolatedCall = !fromRepl && global::TimeWarp.Nuru.NuruCallContext.Current is not null;");
    sb.AppendLine("    if (__isolatedCall)");
    sb.AppendLine("      __nuruCall.Value = new __NuruCall();");
    sb.AppendLine("    __replCommandActive = fromRepl || __isolatedCall;");

    List<RouteDefinition> allRoutesOrdered = RoutesInIndexOrder(app, model);
    JsonArgsEmitter.EmitPrepare(sb, app, allRoutesOrdered);

    int blankConfigurationAt = -1;
    if (app.HasConfiguration)
    {
      ConfigurationEmitter.Emit(sb);
    }
    else if (model.SourceGenDIRequiresMediator || model.UsesMicrosoftDependencyInjection)
    {
      EmitBlankConfiguration(sb);
    }
    else
    {
      blankConfigurationAt = sb.Length;
    }

    string enteringRepl = EnteringReplExpression(app);
    sb.AppendLine("    // Initialize services with the running app");
    sb.AppendLine($"    bool __enteringRepl = __invocation is null && ({enteringRepl});");
    string scopeSuffix = model.Apps.Length > 1 ? $"_{appIndex}" : "";
    string configurationArgument = blankConfigurationAt < 0 ? "configuration" : ConfigurationArgumentPlaceholder;
    string ensureArgs = model.Apps.Any(HasLoggerFactorySource)
      ? $"app, {configurationArgument}, {loggerFactoryFieldName ?? "null"}"
      : $"app, {configurationArgument}";
    if (app.UseMicrosoftDependencyInjection)
    {
      sb.AppendLine($"    EnsureServicesInitialized({ensureArgs});");
      sb.AppendLine($"    await using global::TimeWarp.Nuru.NuruCommandLease __nuruLease = global::TimeWarp.Nuru.NuruCommandLease.Enter(GetServiceProvider{scopeSuffix}(app), fromRepl, static scope => __commandScope{scopeSuffix} = scope, hostRepl: __enteringRepl, isolatedCall: __isolatedCall);");
    }
    else
    {
      sb.AppendLine($"    EnsureServicesInitialized({ensureArgs});");
      sb.AppendLine("    await using global::TimeWarp.Nuru.NuruAsyncLease __nuruLease = __enteringRepl");
      sb.AppendLine("      ? global::TimeWarp.Nuru.NuruAsyncLease.Idle()");
      sb.AppendLine("      : global::TimeWarp.Nuru.NuruAsyncLease.For(fromRepl, EndReplCommandServicesAsync, EndSingleRunServicesAsync);");
    }

    sb.AppendLine();

    string methodSuffix = model.Apps.Length > 1 ? $"_{appIndex}" : "";

    ImmutableArray<RouteDefinition> endpointsForApp = FilterEndpointsForApp(app, model.Endpoints);
    IEnumerable<RouteDefinition> allRoutes = app.RoutesBySpecificity.Concat(endpointsForApp);

    StringBuilder invocationBody = new();
    JsonArgsEmitter.EmitInvocationDispatch(invocationBody, allRoutesOrdered, app, methodSuffix, loggerFactoryFieldName, model.HasGeneratedMediator);
    StringBuilder jsonBody = new();
    JsonArgsEmitter.EmitDispatch(jsonBody, allRoutesOrdered, app, methodSuffix, loggerFactoryFieldName, model.HasGeneratedMediator, forwardRoutes: app.ServeRoute is not null);
    string forwardArgument = app.ServeRoute is not null ? ", __forwardMode" : "";
    sb.AppendLine("    if (__invocation is not null)");
    sb.AppendLine($"      return await {InvocationDispatchMethodName}{methodSuffix}(app, args, routeArgs, cancellationToken, fromRepl, {configurationArgument}, __invocation{forwardArgument}).ConfigureAwait(false);");
    sb.AppendLine();
    sb.AppendLine("    if (__jsonDoc is not null)");
    sb.AppendLine($"      return await {JsonDispatchMethodName}{methodSuffix}(app, args, routeArgs, cancellationToken, fromRepl, {configurationArgument}, __jsonDoc{forwardArgument}).ConfigureAwait(false);");
    sb.AppendLine();
    EmitDeferredDispatchMethod(deferred, InvocationDispatchMethodName + methodSuffix, "global::TimeWarp.Nuru.NuruInvocation __invocation", app, invocationBody);
    EmitDeferredDispatchMethod(deferred, JsonDispatchMethodName + methodSuffix, "global::System.Text.Json.JsonDocument __jsonDoc", app, jsonBody);

    sb.AppendLine("    string? __unknownOption = null;");
    sb.AppendLine("    global::System.Collections.Generic.HashSet<string> __unknownOptionForms = [];");
    sb.AppendLine("    if (!__jsonBuiltInOnly)");
    sb.AppendLine("    {");

    EmitInteractiveFlag(sb, app, methodSuffix);

    HashSet<RouteDefinition> sharedPrefixHelpRoutes =
      RouteHelpEmitter.EmitSharedPrefixHelpChecks(sb, allRoutesOrdered, 4);

    RouteHelpEmitter.EmitGroupHelpChecks(sb, allRoutesOrdered, 4);

    foreach (RouteDefinition route in allRoutes.OrderByDescending(r => r.ComputedSpecificity))
    {
      int routeIndex = allRoutesOrdered.FindIndex(r => ReferenceEquals(r, route));
      if (routeIndex < 0)
      {
        routeIndex = allRoutesOrdered.Count;
        allRoutesOrdered.Add(route);
      }

      RouteMatcherEmitter.Emit(sb, route, routeIndex, app.Services, app.Behaviors, app.CustomConverters, loggerFactoryFieldName, app.UseMicrosoftDependencyInjection, methodSuffix, app.HttpClientConfigurations, sharedPrefixHelpRoutes, app.UseDirectInvoke, model.HasGeneratedMediator, forwardRoutes: app.ServeRoute is not null, verbatimRendererOutput: app.VerbatimRendererOutput);
    }

    sb.AppendLine("    }");
    sb.AppendLine();

    EmitBuiltInFlags(sb, app, methodSuffix);

    EmitNoMatch(sb);

    if (blankConfigurationAt >= 0)
      ResolveBlankConfiguration(sb, blankConfigurationAt, invocationBody.ToString(), jsonBody.ToString());
  }

  private const string InvocationDispatchMethodName = "__DispatchInvocationAsync";
  private const string JsonDispatchMethodName = "__DispatchJsonArgsAsync";

  private static void EmitDeferredDispatchMethod(StringBuilder deferred, string methodName, string subjectParameter, AppModel app, StringBuilder body)
  {
    string forwardParameter = app.ServeRoute is not null ? ", global::TimeWarp.Nuru.NuruForwardMode __forwardMode" : "";
    deferred.AppendLine($"  private static async Task<int> {methodName}");
    deferred.AppendLine("  (");
    deferred.AppendLine("    NuruApp app,");
    deferred.AppendLine("    string[] args,");
    deferred.AppendLine("    string[] routeArgs,");
    deferred.AppendLine("    global::System.Threading.CancellationToken cancellationToken,");
    deferred.AppendLine("    bool fromRepl,");
    deferred.AppendLine("    global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration,");
    deferred.AppendLine($"    {subjectParameter}{forwardParameter}");
    deferred.AppendLine("  )");
    deferred.AppendLine("  {");
    deferred.Append(body);
    deferred.AppendLine("  }");
    deferred.AppendLine();
  }

  private const string ConfigurationArgumentPlaceholder = "\u0001NuruConfigurationArgument\u0001";

  private static void EmitBlankConfiguration(StringBuilder sb)
  {
    sb.AppendLine("    // Minimal configuration for service initialization");
    sb.AppendLine("    global::Microsoft.Extensions.Configuration.IConfigurationRoot configuration =");
    sb.AppendLine("      new global::Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();");
  }

  private static void ResolveBlankConfiguration(StringBuilder sb, int start, params string[] deferredBodies)
  {
    string body = sb.ToString(start, sb.Length - start);
    bool readsConfiguration = ReadsIdentifier(body.Replace(ConfigurationArgumentPlaceholder, string.Empty, StringComparison.Ordinal), "configuration")
      || deferredBodies.Any(deferredBody => ReadsIdentifier(deferredBody, "configuration"));
    sb.Replace(ConfigurationArgumentPlaceholder, readsConfiguration ? "configuration" : "null", start, sb.Length - start);
    if (!readsConfiguration)
      return;

    StringBuilder declaration = new();
    EmitBlankConfiguration(declaration);
    sb.Insert(start, declaration.ToString());
  }

  internal static bool ReadsIdentifier(string text, string identifier)
  {
    int index = 0;
    while ((index = text.IndexOf(identifier, index, StringComparison.Ordinal)) >= 0)
    {
      int end = index + identifier.Length;
      bool startsToken = index == 0 || !(IsIdentifierChar(text[index - 1]) || text[index - 1] == '.');
      bool endsToken = end == text.Length || !IsIdentifierChar(text[end]);
      if (startsToken && endsToken)
        return true;

      index = end;
    }

    return false;
  }

  private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';

  internal static void EmitExclusiveGate(StringBuilder sb, RouteDefinition route, string indent, bool openBlock = false)
  {
    if (!route.IsExclusive)
      return;

    if (openBlock)
      sb.AppendLine($"{indent}{{");
    sb.AppendLine($"{indent}await using global::TimeWarp.Nuru.NuruExclusiveLease __exclusive = await global::TimeWarp.Nuru.NuruExclusiveLease.EnterAsync(app, cancellationToken).ConfigureAwait(false);");
  }

  internal static void EmitExclusiveGateEnd(StringBuilder sb, RouteDefinition route, string indent)
  {
    if (route.IsExclusive)
      sb.AppendLine($"{indent}}}");
  }

  internal static void EmitMissingHandlerOnDispatch(
    StringBuilder sb,
    RouteDefinition route,
    bool useRuntimeDI,
    bool hasGeneratedMediator,
    string indent)
  {
    if (route.Handler.HandlerKind == HandlerKind.Command
        && route.Handler.HandlerVisible
        && route.Handler.NestedHandlerTypeName is null
        && !useRuntimeDI
        && !hasGeneratedMediator)
    {
      sb.AppendLine($"{indent}app.Terminal.WriteErrorLine(\"The TimeWarp.Mediator generated mediator is not available in this compilation.\");");
      sb.AppendLine($"{indent}return 1;");
      return;
    }

    if (!IsMissingHandler(route.Handler))
      return;

    string typeName = route.Handler.FullTypeName ?? route.OriginalPattern;
    sb.AppendLine($"{indent}// {typeName} had no visible handler at build time.");
    sb.AppendLine($"{indent}app.Terminal.WriteErrorLine(\"No handler is registered for {typeName}.\");");
    sb.AppendLine($"{indent}return 1;");
  }

  internal static bool IsMissingHandler(HandlerDefinition handler) =>
    !handler.HandlerVisible && !string.IsNullOrEmpty(handler.HandlerInterfaceName);

  private static ImmutableArray<RouteDefinition> FilterEndpointsForApp
  (
    AppModel app,
    ImmutableArray<RouteDefinition> allEndpoints
  )
  {
    if (!app.FilterGroupTypeNames.IsDefaultOrEmpty && app.FilterGroupTypeNames.Length > 0)
    {
      return
      [
        .. allEndpoints
          .Where(e => !e.IsExplicitOnly && MatchesFilterGroupType(e, app.FilterGroupTypeNames))
          .Select(e => StripGroupPrefixAboveMatchedType(e, app.FilterGroupTypeNames))
      ];
    }

    if (!app.ExplicitEndpointTypes.IsDefaultOrEmpty && app.ExplicitEndpointTypes.Length > 0)
    {
      return
      [
        .. allEndpoints.Where
        (
          e => app.ExplicitEndpointTypes.Any
          (
            t => e.Handler.FullTypeName?.EndsWith(t, StringComparison.Ordinal) == true ||
                 e.Handler.FullTypeName == t
          )
        )
      ];
    }

    if (app.DiscoverEndpoints)
      return [.. allEndpoints.Where(static e => !e.IsExplicitOnly)];

    return [];
  }

  private static bool MatchesFilterGroupType
  (
    RouteDefinition endpoint,
    ImmutableArray<string> filterTypeNames
  )
  {
    if (endpoint.GroupTypeHierarchy.IsDefaultOrEmpty)
      return false;

    return endpoint.GroupTypeHierarchy.Any(typeName =>
      filterTypeNames.Any(filterType =>
        string.Equals(filterType, typeName, StringComparison.OrdinalIgnoreCase)));
  }

  private static RouteDefinition StripGroupPrefixAboveMatchedType
  (
    RouteDefinition endpoint,
    ImmutableArray<string> filterTypeNames
  )
  {
    if (endpoint.GroupTypeHierarchy.IsDefaultOrEmpty || string.IsNullOrEmpty(endpoint.GroupPrefix))
    {
      return endpoint;
    }

    int? matchedIndex = null;
    for (int i = 0; i < endpoint.GroupTypeHierarchy.Length; i++)
    {
      string typeName = endpoint.GroupTypeHierarchy[i];
      if (filterTypeNames.Any(filterType =>
        string.Equals(filterType, typeName, StringComparison.OrdinalIgnoreCase)))
      {
        matchedIndex = i;
        break;
      }
    }

    if (matchedIndex is null)
    {
      return endpoint;
    }

    string[] allPrefixes = endpoint.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    if (matchedIndex.Value >= allPrefixes.Length)
    {
      return endpoint.WithStrippedGroupPrefix(null);
    }

    int startIndex = matchedIndex.Value == 0
      ? matchedIndex.Value + 1
      : matchedIndex.Value;
    string[] effectivePrefixes = allPrefixes[startIndex..];
    string? effectivePrefix = effectivePrefixes.Length > 0
      ? string.Join(" ", effectivePrefixes)
      : null;

    return endpoint.WithStrippedGroupPrefix(effectivePrefix);
  }
}
