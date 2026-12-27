#region Purpose
// Emits alias matching and positional array construction for routes.
#endregion

#region Design
// - The AddServeRoute forward runs after argv parsing and type conversion (their errors stay local) and
//   before the handler check, so a CLI whose handler lives only in the server still forwards.
// - An alias route reuses the primary route's handler; the alias string fully replaces the group prefix and
//   pattern literals, so only non-literal segments need extra matching.
// - The option-forms set distinguishes option flags from option values (for example negative numbers).
// - The positional array includes `--` only when the route explicitly expects it; a token after `--` is never
//   an option value.
// - A raw catch-all positional array holds every token, including `--` and option-shaped tokens, read from
//   `__rawRouteArgs`.
// - Only a typo of a value-taking option owns the next token; a flag typo leaves it positional.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitForward(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    string pattern = EmitterStringUtils.EscapeForStringLiteral(routeDefinition.FullPattern);
    stringBuilder.AppendLine($"      if (!fromRepl && await global::TimeWarp.Nuru.NuruForwarding.TryForwardAsync(app, \"{pattern}\", args, null, __forwardMode, cancellationToken).ConfigureAwait(false) is int __forwardedExit_{routeIndex})");
    stringBuilder.AppendLine($"        return __forwardedExit_{routeIndex};");
  }

  private static void EmitAliasMatch(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    int aliasIndex,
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
    string alias = routeDefinition.AliasesEquatableArray[aliasIndex];
    stringBuilder.AppendLine($"    // Alias: {EscapeXmlComment(alias)}");

    if (routeDefinition.HasRawCatchAll)
    {
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine($"      string[] __outerAliasRouteArgs_{routeIndex} = routeArgs;");
      stringBuilder.AppendLine("      routeArgs = __rawRouteArgs;");
    }

    string[] aliasParts = alias.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    int minPositionalArgs = aliasParts.Length +
      routeDefinition.Parameters.Count(parameterDefinition => !parameterDefinition.IsOptional && !parameterDefinition.IsCatchAll) +
      routeDefinition.SegmentsEquatableArray.Count(eachSegmentDefinition => eachSegmentDefinition is EndOfOptionsSeparatorDefinition);

    string aliasSkipLabel = $"alias_skip_{routeIndex}_{aliasIndex}";

    stringBuilder.AppendLine($"    if (routeArgs.Length >= {minPositionalArgs})");
    stringBuilder.AppendLine("    {");

    string optionConversions;
    if (!routeDefinition.HasRawCatchAll || routeDefinition.HasOptions)
    {
      EmitOptionFormsSet(stringBuilder, routeDefinition, routeIndex);

      stringBuilder.AppendLine($"      int __endOfOptions_{routeIndex} = global::System.Array.IndexOf(routeArgs, \"--\");");
      stringBuilder.AppendLine($"      if (__endOfOptions_{routeIndex} < 0) __endOfOptions_{routeIndex} = routeArgs.Length;");
      stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<int> __consumed_{routeIndex} = [];");

      optionConversions = EmitOptionParsingWithIndexTracking(stringBuilder, routeDefinition, routeIndex, customConverters, minPositionalArgs);
    }
    else
    {
      optionConversions = "";
    }

    EmitPositionalArrayConstruction(stringBuilder, routeDefinition, routeIndex, trackUnknownValues: aliasParts.Length == 0);
    if (!routeDefinition.HasRawCatchAll)
    {
      if (aliasParts.Length > 0)
        EmitUnknownOptionPrefixCheck(stringBuilder, routeIndex, [.. aliasParts], aliasSkipLabel);
      else
        EmitUnknownOptionShapeCheck(stringBuilder, routeIndex, minPositionalArgs, exact: false, GetPositionalLiteralChecks(routeDefinition, aliasParts, includeSegmentLiterals: false), aliasSkipLabel);
      EmitOptionGuardSkip(stringBuilder, routeDefinition, routeIndex, aliasSkipLabel);
    }

    stringBuilder.AppendLine($"      if (__positionalArgs_{routeIndex}.Length < {minPositionalArgs}) goto {aliasSkipLabel};");
    EmitMaxPositionalCheck(stringBuilder, routeDefinition, routeIndex, minPositionalArgs, aliasSkipLabel);

    int positionalIndex = 0;

    foreach (string word in aliasParts)
    {
      stringBuilder.AppendLine(
        $"      if (__positionalArgs_{routeIndex}[{positionalIndex}] != \"{EmitterStringUtils.EscapeForStringLiteral(word)}\") goto {aliasSkipLabel};");
      positionalIndex++;
    }

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      switch (segmentDefinition)
      {
        case LiteralDefinition:
          break;

        case ParameterDefinition parameterDefinition when parameterDefinition.IsCatchAll:
          string catchAllVar = PositionalCaptureVar(parameterDefinition, routeIndex);
          stringBuilder.AppendLine(
            $"      string[] {catchAllVar} = __positionalArgs_{routeIndex}[{positionalIndex}..];");
          break;

        case ParameterDefinition parameterDefinition when parameterDefinition.IsOptional:
          string optVar = PositionalCaptureVar(parameterDefinition, routeIndex);
          stringBuilder.AppendLine(
            $"      string? {optVar} = __positionalArgs_{routeIndex}.Length > {positionalIndex} ? __positionalArgs_{routeIndex}[{positionalIndex}] : null;");
          positionalIndex++;
          break;

        case ParameterDefinition parameterDefinition:
          string reqVar = PositionalCaptureVar(parameterDefinition, routeIndex);
          stringBuilder.AppendLine(
            $"      string {reqVar} = __positionalArgs_{routeIndex}[{positionalIndex}];");
          positionalIndex++;
          break;

        case EndOfOptionsSeparatorDefinition:
          stringBuilder.AppendLine(
            $"      if (__positionalArgs_{routeIndex}[{positionalIndex}] != \"--\") goto {aliasSkipLabel};");
          positionalIndex++;
          break;
      }
    }

    stringBuilder.Append(optionConversions);
    EmitJsonMemberAfterMatch(stringBuilder, routeDefinition, routeIndex);
    EmitTypeConversions(stringBuilder, routeDefinition, routeIndex, customConverters, indent: 6);
    if (forward)
      EmitForward(stringBuilder, routeDefinition, routeIndex);
    InterceptorEmitter.EmitMissingHandlerOnDispatch(stringBuilder, routeDefinition, useRuntimeDI, hasGeneratedMediator, "      ");
    InterceptorEmitter.EmitExclusiveGate(stringBuilder, routeDefinition, "      ", openBlock: true);

    if (behaviors.Length > 0)
    {
      bool commandCreatedByBehavior = routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command;

      BehaviorEmitter.EmitPipelineWrapper(
        stringBuilder, routeDefinition, routeIndex, behaviors, services, indent: 6,
        () => HandlerInvokerEmitter.Emit(stringBuilder, routeDefinition, routeIndex, services, indent: 8, commandAlreadyCreated: commandCreatedByBehavior, loggerFactoryFieldName: loggerFactoryFieldName, useRuntimeDI: useRuntimeDI, runtimeDISuffix: runtimeDISuffix, httpClientConfigurations: httpClientConfigurations, useDirectInvoke: useDirectInvoke, hasGeneratedMediator: hasGeneratedMediator, verbatimRendererOutput: verbatimRendererOutput),
        methodSuffix: runtimeDISuffix);

      stringBuilder.AppendLine("      return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
    }
    else
    {
      HandlerInvokerEmitter.Emit(stringBuilder, routeDefinition, routeIndex, services, indent: 6, loggerFactoryFieldName: loggerFactoryFieldName, useRuntimeDI: useRuntimeDI, runtimeDISuffix: runtimeDISuffix, httpClientConfigurations: httpClientConfigurations, useDirectInvoke: useDirectInvoke, hasGeneratedMediator: hasGeneratedMediator, verbatimRendererOutput: verbatimRendererOutput);
      stringBuilder.AppendLine("      return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
    }

    InterceptorEmitter.EmitExclusiveGateEnd(stringBuilder, routeDefinition, "      ");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine($"    {aliasSkipLabel}:;");
    if (routeDefinition.HasRawCatchAll)
    {
      stringBuilder.AppendLine($"      routeArgs = __outerAliasRouteArgs_{routeIndex};");
      stringBuilder.AppendLine("    }");
    }
  }

  private static void EmitOptionFormsSet(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    List<string> forms = [];
    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      if (optionDefinition.LongForm is not null)
        forms.Add($"\"--{optionDefinition.LongForm}\"");
      if (optionDefinition.ShortForm is not null)
        forms.Add($"\"-{optionDefinition.ShortForm}\"");
    }

    if (forms.Count > 0)
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<string> __optionForms_{routeIndex} = [{string.Join(", ", forms)}];");
    }
    else
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<string> __optionForms_{routeIndex} = [];");
    }
  }

  private static void EmitValueOptionFormsSet(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    List<string> forms = [];
    foreach (OptionDefinition optionDefinition in routeDefinition.Options.Where(eachOptionDefinition => !eachOptionDefinition.IsFlag))
    {
      if (optionDefinition.LongForm is not null)
        forms.Add($"\"--{optionDefinition.LongForm}\"");
      if (optionDefinition.ShortForm is not null)
        forms.Add($"\"-{optionDefinition.ShortForm}\"");
    }

    stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<string> __valueOptionForms_{routeIndex} = [{string.Join(", ", forms)}];");
  }

  private static void EmitPositionalArrayConstruction(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, bool trackUnknownValues)
  {
    if (routeDefinition.HasRawCatchAll)
    {
      stringBuilder.AppendLine($"      string[] __positionalArgs_{routeIndex} = routeArgs;");
      return;
    }

    stringBuilder.AppendLine($"      string? __unknownOption_{routeIndex} = null;");
    stringBuilder.AppendLine($"      global::System.Collections.Generic.List<string> __positionalList_{routeIndex} = [];");
    if (trackUnknownValues)
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.List<string> __positionalNoValues_{routeIndex} = [];");
      stringBuilder.AppendLine($"      int __unknownAt_{routeIndex} = -2;");
      EmitValueOptionFormsSet(stringBuilder, routeDefinition, routeIndex);
    }

    stringBuilder.AppendLine("      for (int __i = 0; __i < routeArgs.Length; __i++)");
    stringBuilder.AppendLine("      {");

    if (!routeDefinition.HasEndOfOptions)
    {
      stringBuilder.AppendLine($"        if (__i == __endOfOptions_{routeIndex} && routeArgs[__i] == \"--\") continue;");
    }

    stringBuilder.AppendLine($"        if (__consumed_{routeIndex}.Contains(__i)) continue;");

    stringBuilder.AppendLine($"        if (__i < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i]) && global::TimeWarp.Nuru.NuruUnknownOption.IsOptionLike(routeArgs[__i]))");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine($"          __unknownOption_{routeIndex} ??= routeArgs[__i];");
    if (trackUnknownValues)
      stringBuilder.AppendLine($"          __unknownAt_{routeIndex} = global::TimeWarp.Nuru.NuruUnknownOption.TakesValue(routeArgs[__i], __optionForms_{routeIndex}, __valueOptionForms_{routeIndex}) ? __i : -2;");
    stringBuilder.AppendLine("          continue;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine($"        __positionalList_{routeIndex}.Add(routeArgs[__i]);");
    if (trackUnknownValues)
    {
      stringBuilder.AppendLine($"        if (__i != __unknownAt_{routeIndex} + 1 || __i >= __endOfOptions_{routeIndex}) __positionalNoValues_{routeIndex}.Add(routeArgs[__i]);");
    }

    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine($"      string[] __positionalArgs_{routeIndex} = [.. __positionalList_{routeIndex}];");
  }
}
