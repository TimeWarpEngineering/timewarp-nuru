#region Purpose
// Emits pattern matching code for individual routes.
// Generates C# pattern matching expressions for each route definition.
#endregion
#region Design
// UNIFIED MATCHING: All routes use EmitMatch. One code path, so a behavioral concern
// cannot be added to a simple path and forgotten in a complex one.
// BUILT-IN FLAG SKIP GUARD: Routes with no literals (empty pattern) must skip built-in flags
// like --help REGARDLESS of whether they have required parameters. The check is `hasNoLiterals`
// not `minPositionalArgs == 0`. Without this, --help gets consumed as a parameter value.
//
// ALIAS MATCHING: The alias string is a COMPLETE replacement for groupPrefix + pattern literals.
// EmitAliasMatch must NOT re-emit literal segments from route.Segments — they are already
// encoded in the alias parts. Only parameters, catch-all, and end-of-options segments are emitted.
//
// POSITIONAL LENGTH: A route with no catch-all accepts at most its required positionals plus
// its optional (non-catch-all) positionals. Extra tokens skip the route. A catch-all takes the rest.
// Unknown options never reach the positional list (see UNKNOWN OPTIONS).
//
// UNKNOWN OPTIONS: An option-shaped token before "--" that no declared option consumed
// (NuruUnknownOption.IsOptionLike: not "-", not a number) is held out of the positional list.
// The route never runs with one. When the route's leading literals match (or, for a route with no
// leading literal, when the positional args fit the route's shape), the token and the route's option
// forms are recorded in __unknownOption / __unknownOptionForms and matching moves on. A later route or
// built-in can still match; if none does, the no-match fallback names the option and exits 1.
// The REPL calls the same ExecuteRouteAsync, so a REPL line fails the same way.
//
// RAW CATCH-ALL: {**name} is a catch-all that copies every unconsumed-check-free token,
// including option-shaped tokens, "--", and --key=value. The matcher swaps routeArgs for
// __rawRouteArgs (json-args peeled, configuration overrides kept) and restores it on skip.
// It does not skip built-in flags, does not record unknown options, and does not answer --help.
// A route with no options skips the option-form locals so they are not unused.
//
// OPTION GUARDS: A missing required option, a missing required value, or an absent unbound
// discriminator flag sets __optionMissing_N instead of skipping at once. The skip runs after the
// unknown-option check, so a close typo of the missing form is recorded and suggested.
// A route with no leading literal checks its shape (length and literals) at the same point, before
// the guard skip. The shape check also tries the positional args without the token right
// after an unknown option, because that token is likely the option's value ("{file} --outpt out").
// Only a typo of a value-taking option drops it; a flag typo leaves the next token positional.
// Option type conversions run after that skip, because a missing value must skip, not error.
// A present option whose value is required sets the guard when no value token was taken, even
// when a property default seeded the raw string. An optional value ({mode?}, nullable) still
// binds that default. A repeated option with a required element does the same for a bare flag.
// Guards take the skip label of the block they are in; an alias block jumping to route_skip_N
// would jump backward to before itself.
//
// FILE/DIRECTORY INFO: FileInfo and DirectoryInfo constructors throw
// ArgumentException, PathTooLongException, NotSupportedException,
// UnauthorizedAccessException, and SecurityException. Catch Exception so any of
// those stay on the invalid-value exit instead of escaping the route.
//
// TYPED ARRAY CONVERSION: Catch-all parameters and repeated options convert each
// element through BuiltInElementParse: GetBuiltInTryConversion, or Uri.TryCreate and
// the FileInfo / DirectoryInfo constructor for the built-ins with no TryParse. A failed
// conversion, including overflow, writes the invalid-value line and returns 1.
// DateTimeOffset and Version use that same TryParse map as scalar parameters.
//
// SHARED PREFIX HELP: Routes that share leading literals are printed together by
// EmitSharedPrefixHelpChecks. EmitPerRouteHelpCheck skips those routes. A prefix
// with one route keeps the single-route help check beside that route's matcher.
//
// JSON MEMBERS: Option parsing records an argv reject flag and does not return.
// The error is written only after the route literals match, so a different
// command, --help, and --capabilities are not rejected. A required JSON member
// cannot be supplied on the argv path, so that call exits 1 and names --json-args.
// - Matching is two-pass: options are extracted first with consumed indices tracked, so they may interleave
//   with positionals; then literals match and parameters extract in one pass over all segments so
//   `positionalIndex` stays aligned.
// - A raw catch-all with no options emits no option locals; an invalid raw route that still declares options
//   keeps them so the handler compiles (the analyzer already fails that build).
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  public static void Emit(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<BehaviorDefinition> behaviors = default,
    ImmutableArray<CustomConverterDefinition> customConverters = default,
    string? loggerFactoryFieldName = null,
    bool useRuntimeDI = false,
    string runtimeDISuffix = "",
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default,
    HashSet<RouteDefinition>? sharedPrefixHelpRoutes = null,
    bool useDirectInvoke = false,
    bool hasGeneratedMediator = false,
    bool forwardRoutes = false,
    bool verbatimRendererOutput = false)
  {
    if (behaviors.IsDefault)
      behaviors = [];
    if (customConverters.IsDefault)
      customConverters = [];

    sb.AppendLine(
      $"    // Route: {EscapeXmlComment(route.FullPattern)}");

    RouteHelpEmitter.EmitPerRouteHelpCheck(sb, route, routeIndex, sharedPrefixHelpRoutes);

    bool forward = forwardRoutes && !route.IsLocalOnly;
    EmitMatch(sb, route, routeIndex, services, behaviors, customConverters, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, httpClientConfigurations, useDirectInvoke, hasGeneratedMediator, forward, verbatimRendererOutput);

    foreach (string alias in route.Aliases)
    {
      EmitAliasMatch(sb, route, routeIndex, alias, services, behaviors, customConverters, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, httpClientConfigurations, useDirectInvoke, hasGeneratedMediator, forward, verbatimRendererOutput);
    }

    sb.AppendLine();
  }

  private static void EmitMatch(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<BehaviorDefinition> behaviors,
    ImmutableArray<CustomConverterDefinition> customConverters,
    string? loggerFactoryFieldName,
    bool useRuntimeDI,
    string runtimeDISuffix,
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations,
    bool useDirectInvoke,
    bool hasGeneratedMediator,
    bool forward,
    bool verbatimRendererOutput)
  {
    int minPositionalArgs = route.PositionalMatchSegments.Count() + route.Parameters.Count(p => !p.IsOptional && !p.IsCatchAll);

    if (route.HasRawCatchAll)
    {
      sb.AppendLine("    {");
      sb.AppendLine($"      string[] __outerRouteArgs_{routeIndex} = routeArgs;");
      sb.AppendLine("      routeArgs = __rawRouteArgs;");
    }

    sb.AppendLine($"    if (routeArgs.Length >= {minPositionalArgs})");
    sb.AppendLine("    {");

    bool hasNoLiterals = !route.PositionalMatchSegments.Any();
    bool isBuiltInFlagRoute = route.OriginalPattern is "--help" or "-h" or "--version" or "--capabilities";
    if (hasNoLiterals && !isBuiltInFlagRoute && !route.HasRawCatchAll)
    {
      sb.AppendLine("      // Skip built-in flags for routes with no literals (default/options-only)");
      sb.AppendLine($"      if (routeArgs is {BuiltInFlags.PatternMatchExpression})");
      sb.AppendLine($"        goto route_skip_{routeIndex};");
    }

    string optionConversions;
    bool parseOptions = !route.HasRawCatchAll || route.HasOptions;
    if (parseOptions)
    {
      EmitOptionFormsSet(sb, route, routeIndex);

      sb.AppendLine($"      int __endOfOptions_{routeIndex} = global::System.Array.IndexOf(routeArgs, \"--\");");
      sb.AppendLine($"      if (__endOfOptions_{routeIndex} < 0) __endOfOptions_{routeIndex} = routeArgs.Length;");

      sb.AppendLine($"      global::System.Collections.Generic.HashSet<int> __consumed_{routeIndex} = [];");

      optionConversions = EmitOptionParsingWithIndexTracking(sb, route, routeIndex, customConverters, minPositionalArgs);
    }
    else
    {
      optionConversions = "";
    }

    List<string> literalPrefix = RouteHelpEmitter.GetLiteralPrefix(route);
    EmitPositionalArrayConstruction(sb, route, routeIndex, trackUnknownValues: literalPrefix.Count == 0);

    if (!route.HasRawCatchAll)
    {
      if (literalPrefix.Count > 0)
        EmitUnknownOptionPrefixCheck(sb, routeIndex, literalPrefix, $"route_skip_{routeIndex}");
      else
        EmitUnknownOptionShapeCheck(sb, routeIndex, minPositionalArgs, exact: !route.HasOptionalPositionalParams && !route.HasCatchAll, GetPositionalLiteralChecks(route, route.GroupPrefix?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [], includeSegmentLiterals: true), $"route_skip_{routeIndex}");
      EmitOptionGuardSkip(sb, route, routeIndex, $"route_skip_{routeIndex}");
    }

    sb.Append(optionConversions);

    sb.AppendLine($"      if (__positionalArgs_{routeIndex}.Length < {minPositionalArgs}) goto route_skip_{routeIndex};");

    EmitMaxPositionalCheck(sb, route, routeIndex, minPositionalArgs, $"route_skip_{routeIndex}");

    int positionalIndex = 0;

    if (!string.IsNullOrEmpty(route.GroupPrefix))
    {
      foreach (string word in route.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries))
      {
        sb.AppendLine(
          $"      if (__positionalArgs_{routeIndex}[{positionalIndex}] != \"{EmitterStringUtils.EscapeForStringLiteral(word)}\") goto route_skip_{routeIndex};");
        positionalIndex++;
      }
    }

    foreach (SegmentDefinition segment in route.Segments)
    {
      switch (segment)
      {
        case LiteralDefinition literal:
          sb.AppendLine(
            $"      if (__positionalArgs_{routeIndex}[{positionalIndex}] != \"{EmitterStringUtils.EscapeForStringLiteral(literal.Value)}\") goto route_skip_{routeIndex};");
          positionalIndex++;
          break;

        case ParameterDefinition param when param.IsCatchAll:
          string catchAllVar = PositionalCaptureVar(param, routeIndex);
          sb.AppendLine(
            $"      string[] {catchAllVar} = __positionalArgs_{routeIndex}[{positionalIndex}..];");
          break;

        case ParameterDefinition param when param.IsOptional:
          string optVar = PositionalCaptureVar(param, routeIndex);
          sb.AppendLine(
            $"      string? {optVar} = __positionalArgs_{routeIndex}.Length > {positionalIndex} ? __positionalArgs_{routeIndex}[{positionalIndex}] : null;");
          positionalIndex++;
          break;

        case ParameterDefinition param:
          string reqVar = PositionalCaptureVar(param, routeIndex);
          sb.AppendLine(
            $"      string {reqVar} = __positionalArgs_{routeIndex}[{positionalIndex}];");
          positionalIndex++;
          break;

        case EndOfOptionsSeparatorDefinition:
          sb.AppendLine(
            $"      if (__positionalArgs_{routeIndex}[{positionalIndex}] != \"--\") goto route_skip_{routeIndex};");
          positionalIndex++;
          break;
      }
    }

    EmitJsonMemberAfterMatch(sb, route, routeIndex);

    EmitTypeConversions(sb, route, routeIndex, customConverters, indent: 6);
    if (forward)
      EmitForward(sb, route, routeIndex);
    InterceptorEmitter.EmitMissingHandlerOnDispatch(sb, route, useRuntimeDI, hasGeneratedMediator, "      ");
    InterceptorEmitter.EmitExclusiveGate(sb, route, "      ", openBlock: true);

    if (behaviors.Length > 0)
    {
      bool commandCreatedByBehavior = route.Handler.HandlerKind == HandlerKind.Command;

      BehaviorEmitter.EmitPipelineWrapper(
        sb, route, routeIndex, behaviors, services, indent: 6,
        () => HandlerInvokerEmitter.Emit(sb, route, routeIndex, services, indent: 8, commandAlreadyCreated: commandCreatedByBehavior, loggerFactoryFieldName: loggerFactoryFieldName, useRuntimeDI: useRuntimeDI, runtimeDISuffix: runtimeDISuffix, httpClientConfigurations: httpClientConfigurations, useDirectInvoke: useDirectInvoke, hasGeneratedMediator: hasGeneratedMediator, verbatimRendererOutput: verbatimRendererOutput),
        methodSuffix: runtimeDISuffix);

      sb.AppendLine("      return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
    }
    else
    {
      HandlerInvokerEmitter.Emit(sb, route, routeIndex, services, indent: 6, loggerFactoryFieldName: loggerFactoryFieldName, useRuntimeDI: useRuntimeDI, runtimeDISuffix: runtimeDISuffix, httpClientConfigurations: httpClientConfigurations, useDirectInvoke: useDirectInvoke, hasGeneratedMediator: hasGeneratedMediator, verbatimRendererOutput: verbatimRendererOutput);
      sb.AppendLine("      return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
    }

    InterceptorEmitter.EmitExclusiveGateEnd(sb, route, "      ");
    sb.AppendLine("    }");
    sb.AppendLine($"    route_skip_{routeIndex}:;");
    if (route.HasRawCatchAll)
    {
      sb.AppendLine($"      routeArgs = __outerRouteArgs_{routeIndex};");
      sb.AppendLine("    }");
    }
  }

  private static void EmitMaxPositionalCheck(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    int minPositionalArgs,
    string skipLabel)
  {
    if (route.HasCatchAll)
      return;

    int optionalCount = 0;
    foreach (ParameterDefinition parameter in route.Parameters)
    {
      if (parameter.IsOptional && !parameter.IsCatchAll)
        optionalCount++;
    }

    int maxPositionalArgs = minPositionalArgs + optionalCount;
    sb.AppendLine($"      if (__positionalArgs_{routeIndex}.Length > {maxPositionalArgs}) goto {skipLabel};");
  }
}
