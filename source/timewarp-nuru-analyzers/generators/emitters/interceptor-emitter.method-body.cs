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
  private static void EmitMethodBody(StringBuilder stringBuilder, StringBuilder deferredStringBuilder, AppModel appModel, int appIndex, GeneratorModel generatorModel, string? loggerFactoryFieldName)
  {
    stringBuilder.AppendLine("    bool __isolatedCall = !fromRepl && global::TimeWarp.Nuru.NuruCallContext.CurrentNuruCallContext is not null;");
    stringBuilder.AppendLine("    if (__isolatedCall)");
    stringBuilder.AppendLine("      __nuruCall.Value = new __NuruCall();");
    stringBuilder.AppendLine("    __replCommandActive = fromRepl || __isolatedCall;");

    List<RouteDefinition> allRoutesOrdered = RoutesInIndexOrder(appModel, generatorModel);
    JsonArgsEmitter.EmitPrepare(stringBuilder, appModel, allRoutesOrdered);

    int blankConfigurationAt = -1;
    if (appModel.HasConfiguration)
    {
      ConfigurationEmitter.Emit(stringBuilder);
    }
    else if (generatorModel.SourceGenDIRequiresMediator || generatorModel.UsesMicrosoftDependencyInjection)
    {
      EmitBlankConfiguration(stringBuilder);
    }
    else
    {
      blankConfigurationAt = stringBuilder.Length;
    }

    string enteringRepl = EnteringReplExpression(appModel);
    stringBuilder.AppendLine("    // Initialize services with the running app");
    stringBuilder.AppendLine($"    bool __enteringRepl = __invocation is null && ({enteringRepl});");
    string scopeSuffix = generatorModel.AppsEquatableArray.Length > 1 ? $"_{appIndex}" : "";
    string configurationArgument = blankConfigurationAt < 0 ? "configuration" : ConfigurationArgumentPlaceholder;
    string ensureArgs = generatorModel.AppsEquatableArray.Any(HasLoggerFactorySource)
      ? $"app, {configurationArgument}, {loggerFactoryFieldName ?? "null"}"
      : $"app, {configurationArgument}";
    if (appModel.UseMicrosoftDependencyInjection)
    {
      stringBuilder.AppendLine($"    EnsureServicesInitialized({ensureArgs});");
      stringBuilder.AppendLine($"    await using global::TimeWarp.Nuru.NuruCommandLease __nuruLease = global::TimeWarp.Nuru.NuruCommandLease.Enter(GetServiceProvider{scopeSuffix}(app), fromRepl, static scope => __commandScope{scopeSuffix} = scope, hostRepl: __enteringRepl, isolatedCall: __isolatedCall);");
    }
    else
    {
      stringBuilder.AppendLine($"    EnsureServicesInitialized({ensureArgs});");
      stringBuilder.AppendLine("    await using global::TimeWarp.Nuru.NuruAsyncLease __nuruLease = __enteringRepl");
      stringBuilder.AppendLine("      ? global::TimeWarp.Nuru.NuruAsyncLease.Idle()");
      stringBuilder.AppendLine("      : global::TimeWarp.Nuru.NuruAsyncLease.For(fromRepl, EndReplCommandServicesAsync, EndSingleRunServicesAsync);");
    }

    stringBuilder.AppendLine();

    string methodSuffix = generatorModel.AppsEquatableArray.Length > 1 ? $"_{appIndex}" : "";

    ImmutableArray<RouteDefinition> endpointsForApp = FilterEndpointsForApp(appModel, generatorModel.EndpointsEquatableArray);
    IEnumerable<RouteDefinition> allRoutes = appModel.RoutesBySpecificity.Concat(endpointsForApp);

    StringBuilder invocationBodyStringBuilder = new();
    JsonArgsEmitter.EmitInvocationDispatch(invocationBodyStringBuilder, allRoutesOrdered, appModel, methodSuffix, loggerFactoryFieldName, generatorModel.HasGeneratedMediator);
    StringBuilder jsonBodyStringBuilder = new();
    JsonArgsEmitter.EmitDispatch(jsonBodyStringBuilder, allRoutesOrdered, appModel, methodSuffix, loggerFactoryFieldName, generatorModel.HasGeneratedMediator, forwardRoutes: appModel.ServeRouteModel is not null);
    string forwardArgument = appModel.ServeRouteModel is not null ? ", __forwardMode" : "";
    stringBuilder.AppendLine("    if (__invocation is not null)");
    stringBuilder.AppendLine($"      return await {InvocationDispatchMethodName}{methodSuffix}(app, args, routeArgs, cancellationToken, fromRepl, {configurationArgument}, __invocation{forwardArgument}).ConfigureAwait(false);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (__jsonDoc is not null)");
    stringBuilder.AppendLine($"      return await {JsonDispatchMethodName}{methodSuffix}(app, args, routeArgs, cancellationToken, fromRepl, {configurationArgument}, __jsonDoc{forwardArgument}).ConfigureAwait(false);");
    stringBuilder.AppendLine();
    EmitDeferredDispatchMethod(deferredStringBuilder, InvocationDispatchMethodName + methodSuffix, "global::TimeWarp.Nuru.NuruInvocation __invocation", appModel, invocationBodyStringBuilder);
    EmitDeferredDispatchMethod(deferredStringBuilder, JsonDispatchMethodName + methodSuffix, "global::System.Text.Json.JsonDocument __jsonDoc", appModel, jsonBodyStringBuilder);

    stringBuilder.AppendLine("    string? __unknownOption = null;");
    stringBuilder.AppendLine("    global::System.Collections.Generic.HashSet<string> __unknownOptionForms = [];");
    stringBuilder.AppendLine("    if (!__jsonBuiltInOnly)");
    stringBuilder.AppendLine("    {");

    EmitInteractiveFlag(stringBuilder, appModel, methodSuffix);

    HashSet<RouteDefinition> sharedPrefixHelpRoutes =
      RouteHelpEmitter.EmitSharedPrefixHelpChecks(stringBuilder, allRoutesOrdered, 4);

    RouteHelpEmitter.EmitGroupHelpChecks(stringBuilder, allRoutesOrdered, 4);

    foreach (RouteDefinition routeDefinition in allRoutes.OrderByDescending(eachRouteDefinition => eachRouteDefinition.ComputedSpecificity))
    {
      int routeIndex = allRoutesOrdered.FindIndex(eachRouteDefinition => ReferenceEquals(eachRouteDefinition, routeDefinition));
      if (routeIndex < 0)
      {
        routeIndex = allRoutesOrdered.Count;
        allRoutesOrdered.Add(routeDefinition);
      }

      RouteMatcherEmitter.Emit(stringBuilder, routeDefinition, routeIndex, appModel.ServicesEquatableArray, appModel.BehaviorsEquatableArray, appModel.CustomConvertersEquatableArray, loggerFactoryFieldName, appModel.UseMicrosoftDependencyInjection, methodSuffix, appModel.HttpClientConfigurationsEquatableArray, sharedPrefixHelpRoutes, appModel.UseDirectInvoke, generatorModel.HasGeneratedMediator, forwardRoutes: appModel.ServeRouteModel is not null, verbatimRendererOutput: appModel.VerbatimRendererOutput);
    }

    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    EmitBuiltInFlags(stringBuilder, appModel, methodSuffix);

    EmitNoMatch(stringBuilder);

    if (blankConfigurationAt >= 0)
      ResolveBlankConfiguration(stringBuilder, blankConfigurationAt, invocationBodyStringBuilder.ToString(), jsonBodyStringBuilder.ToString());
  }

  private const string InvocationDispatchMethodName = "__DispatchInvocationAsync";
  private const string JsonDispatchMethodName = "__DispatchJsonArgsAsync";

  private static void EmitDeferredDispatchMethod(StringBuilder deferredStringBuilder, string methodName, string subjectParameter, AppModel appModel, StringBuilder bodyStringBuilder)
  {
    string forwardParameter = appModel.ServeRouteModel is not null ? ", global::TimeWarp.Nuru.NuruForwardMode __forwardMode" : "";
    deferredStringBuilder.AppendLine($"  private static async Task<int> {methodName}");
    deferredStringBuilder.AppendLine("  (");
    deferredStringBuilder.AppendLine("    NuruApp app,");
    deferredStringBuilder.AppendLine("    string[] args,");
    deferredStringBuilder.AppendLine("    string[] routeArgs,");
    deferredStringBuilder.AppendLine("    global::System.Threading.CancellationToken cancellationToken,");
    deferredStringBuilder.AppendLine("    bool fromRepl,");
    deferredStringBuilder.AppendLine("    global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration,");
    deferredStringBuilder.AppendLine($"    {subjectParameter}{forwardParameter}");
    deferredStringBuilder.AppendLine("  )");
    deferredStringBuilder.AppendLine("  {");
    deferredStringBuilder.Append(bodyStringBuilder);
    deferredStringBuilder.AppendLine("  }");
    deferredStringBuilder.AppendLine();
  }

  private const string ConfigurationArgumentPlaceholder = "\u0001NuruConfigurationArgument\u0001";

  private static void EmitBlankConfiguration(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("    // Minimal configuration for service initialization");
    stringBuilder.AppendLine("    global::Microsoft.Extensions.Configuration.IConfigurationRoot configuration =");
    stringBuilder.AppendLine("      new global::Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();");
  }

  private static void ResolveBlankConfiguration(StringBuilder stringBuilder, int start, params string[] deferredBodies)
  {
    string body = stringBuilder.ToString(start, stringBuilder.Length - start);
    bool readsConfiguration = ReadsIdentifier(body.Replace(ConfigurationArgumentPlaceholder, string.Empty, StringComparison.Ordinal), "configuration")
      || deferredBodies.Any(deferredBody => ReadsIdentifier(deferredBody, "configuration"));
    stringBuilder.Replace(ConfigurationArgumentPlaceholder, readsConfiguration ? "configuration" : "null", start, stringBuilder.Length - start);
    if (!readsConfiguration)
      return;

    StringBuilder declarationStringBuilder = new();
    EmitBlankConfiguration(declarationStringBuilder);
    stringBuilder.Insert(start, declarationStringBuilder.ToString());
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

  internal static void EmitExclusiveGate(StringBuilder stringBuilder, RouteDefinition routeDefinition, string indent, bool openBlock = false)
  {
    if (!routeDefinition.IsExclusive)
      return;

    if (openBlock)
      stringBuilder.AppendLine($"{indent}{{");
    stringBuilder.AppendLine($"{indent}await using global::TimeWarp.Nuru.NuruExclusiveLease __exclusive = await global::TimeWarp.Nuru.NuruExclusiveLease.EnterAsync(app, cancellationToken).ConfigureAwait(false);");
  }

  internal static void EmitExclusiveGateEnd(StringBuilder stringBuilder, RouteDefinition routeDefinition, string indent)
  {
    if (routeDefinition.IsExclusive)
      stringBuilder.AppendLine($"{indent}}}");
  }

  internal static void EmitMissingHandlerOnDispatch(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    bool useRuntimeDI,
    bool hasGeneratedMediator,
    string indent)
  {
    if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command
        && routeDefinition.HandlerDefinition.HandlerVisible
        && routeDefinition.HandlerDefinition.NestedHandlerTypeName is null
        && !useRuntimeDI
        && !hasGeneratedMediator)
    {
      stringBuilder.AppendLine($"{indent}app.Terminal.WriteErrorLine(\"The TimeWarp.Mediator generated mediator is not available in this compilation.\");");
      stringBuilder.AppendLine($"{indent}return 1;");
      return;
    }

    if (!IsMissingHandler(routeDefinition.HandlerDefinition))
      return;

    string typeName = routeDefinition.HandlerDefinition.FullTypeName ?? routeDefinition.OriginalPattern;
    stringBuilder.AppendLine($"{indent}// {typeName} had no visible handler at build time.");
    stringBuilder.AppendLine($"{indent}app.Terminal.WriteErrorLine(\"No handler is registered for {typeName}.\");");
    stringBuilder.AppendLine($"{indent}return 1;");
  }

  internal static bool IsMissingHandler(HandlerDefinition handlerDefinition) =>
    !handlerDefinition.HandlerVisible && !string.IsNullOrEmpty(handlerDefinition.HandlerInterfaceName);

  private static ImmutableArray<RouteDefinition> FilterEndpointsForApp
  (
    AppModel appModel,
    ImmutableArray<RouteDefinition> allEndpoints
  )
  {
    if (!appModel.FilterGroupTypeNamesEquatableArray.IsDefaultOrEmpty && appModel.FilterGroupTypeNamesEquatableArray.Length > 0)
    {
      return
      [
        .. allEndpoints
          .Where(routeDefinition => !routeDefinition.IsExplicitOnly && MatchesFilterGroupType(routeDefinition, appModel.FilterGroupTypeNamesEquatableArray))
          .Select(routeDefinition => StripGroupPrefixAboveMatchedType(routeDefinition, appModel.FilterGroupTypeNamesEquatableArray))
      ];
    }

    if (!appModel.ExplicitEndpointTypesEquatableArray.IsDefaultOrEmpty && appModel.ExplicitEndpointTypesEquatableArray.Length > 0)
    {
      return
      [
        .. allEndpoints.Where
        (
          routeDefinition => appModel.ExplicitEndpointTypesEquatableArray.Any
          (
            t => routeDefinition.HandlerDefinition.FullTypeName?.EndsWith(t, StringComparison.Ordinal) == true ||
                 routeDefinition.HandlerDefinition.FullTypeName == t
          )
        )
      ];
    }

    if (appModel.DiscoverEndpoints)
      return [.. allEndpoints.Where(static routeDefinition => !routeDefinition.IsExplicitOnly)];

    return [];
  }

  private static bool MatchesFilterGroupType
  (
    RouteDefinition endpointRouteDefinition,
    ImmutableArray<string> filterTypeNames
  )
  {
    if (endpointRouteDefinition.GroupTypeHierarchyEquatableArray.IsDefaultOrEmpty)
      return false;

    return endpointRouteDefinition.GroupTypeHierarchyEquatableArray.Any(typeName =>
      filterTypeNames.Any(filterType =>
        string.Equals(filterType, typeName, StringComparison.OrdinalIgnoreCase)));
  }

  private static RouteDefinition StripGroupPrefixAboveMatchedType
  (
    RouteDefinition endpointRouteDefinition,
    ImmutableArray<string> filterTypeNames
  )
  {
    if (endpointRouteDefinition.GroupTypeHierarchyEquatableArray.IsDefaultOrEmpty || string.IsNullOrEmpty(endpointRouteDefinition.GroupPrefix))
    {
      return endpointRouteDefinition;
    }

    int? matchedIndex = null;
    for (int i = 0; i < endpointRouteDefinition.GroupTypeHierarchyEquatableArray.Length; i++)
    {
      string typeName = endpointRouteDefinition.GroupTypeHierarchyEquatableArray[i];
      if (filterTypeNames.Any(filterType =>
        string.Equals(filterType, typeName, StringComparison.OrdinalIgnoreCase)))
      {
        matchedIndex = i;
        break;
      }
    }

    if (matchedIndex is null)
    {
      return endpointRouteDefinition;
    }

    string[] allPrefixes = endpointRouteDefinition.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    if (matchedIndex.Value >= allPrefixes.Length)
    {
      return endpointRouteDefinition.WithStrippedGroupPrefix(null);
    }

    int startIndex = matchedIndex.Value == 0
      ? matchedIndex.Value + 1
      : matchedIndex.Value;
    string[] effectivePrefixes = allPrefixes[startIndex..];
    string? effectivePrefix = effectivePrefixes.Length > 0
      ? string.Join(" ", effectivePrefixes)
      : null;

    return endpointRouteDefinition.WithStrippedGroupPrefix(effectivePrefix);
  }
}
