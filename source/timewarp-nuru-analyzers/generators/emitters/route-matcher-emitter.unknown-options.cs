#region Purpose
// Emits unknown-option tracking and option guard code for routes.
#endregion

#region Design
// - A route never runs with an unknown option; the option and the route's option forms are recorded for the
//   no-match error. An empty literal prefix emits nothing.
// - A route with no leading literal records the option only when the positional args fit it (minimum or exact
//   count, every literal in place), trying the args as built and without the token after each unknown option
//   that typos a value-taking option.
// - The unknown-option check emits before the option-guard skip so a typo of the missing form is recorded
//   first.
// - Typed and catch-all positional captures use a unique temp name before conversion; untyped ones use the
//   __bound_ local from CSharpIdentifierUtils.BindingLocal.
// - The trailing values of the rightmost greedy repeated-option run go back to unbound required positionals;
//   an optional positional adds nothing, and the run keeps one value when its element is required.
// - A match guard exists for an unbound discriminator flag, a required value option, an option whose value is
//   required when given, or a repeated option with a required element.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitUnknownOptionPrefixCheck(StringBuilder stringBuilder, int routeIndex, List<string> literalPrefix, string skipLabel)
  {
    if (literalPrefix.Count == 0)
      return;

    StringBuilder prefixConditionStringBuilder = new($"__positionalArgs_{routeIndex}.Length >= {literalPrefix.Count}");
    for (int i = 0; i < literalPrefix.Count; i++)
    {
      prefixConditionStringBuilder.Append($" && __positionalArgs_{routeIndex}[{i}] == \"{EmitterStringUtils.EscapeForStringLiteral(literalPrefix[i])}\"");
    }

    stringBuilder.AppendLine($"      if (__unknownOption_{routeIndex} is not null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        if ({prefixConditionStringBuilder})");
    stringBuilder.AppendLine("        {");
    EmitUnknownOptionRecord(stringBuilder, routeIndex, indent: 10);
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine($"        goto {skipLabel};");
    stringBuilder.AppendLine("      }");
  }

  private static void EmitUnknownOptionShapeCheck(
    StringBuilder stringBuilder,
    int routeIndex,
    int minPositionalArgs,
    bool exact,
    List<(int Index, string Value)> literalChecks,
    string skipLabel)
  {
    string Fits(string list)
    {
      StringBuilder conditionStringBuilder = new($"{list}.Count >= {minPositionalArgs}");
      if (exact)
        conditionStringBuilder.Append($" && {list}.Count == {minPositionalArgs}");
      foreach ((int index, string value) in literalChecks)
        conditionStringBuilder.Append($" && {list}.Count > {index} && {list}[{index}] == \"{EmitterStringUtils.EscapeForStringLiteral(value)}\"");
      return conditionStringBuilder.ToString();
    }

    stringBuilder.AppendLine($"      if (__unknownOption_{routeIndex} is not null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        if (({Fits($"__positionalList_{routeIndex}")}) || ({Fits($"__positionalNoValues_{routeIndex}")}))");
    stringBuilder.AppendLine("        {");
    EmitUnknownOptionRecord(stringBuilder, routeIndex, indent: 10);
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine($"        goto {skipLabel};");
    stringBuilder.AppendLine("      }");
  }

  private static List<(int Index, string Value)> GetPositionalLiteralChecks(RouteDefinition routeDefinition, string[] prefixWords, bool includeSegmentLiterals)
  {
    List<(int Index, string Value)> checks = [];
    int positionalIndex = 0;
    foreach (string word in prefixWords)
      checks.Add((positionalIndex++, word));

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      switch (segmentDefinition)
      {
        case LiteralDefinition literalDefinition when includeSegmentLiterals:
          checks.Add((positionalIndex++, literalDefinition.Value));
          break;
        case ParameterDefinition parameterDefinition when parameterDefinition.IsCatchAll:
          return checks;
        case ParameterDefinition:
          positionalIndex++;
          break;
        case EndOfOptionsSeparatorDefinition:
          checks.Add((positionalIndex++, "--"));
          break;
      }
    }

    return checks;
  }

  private static void EmitUnknownOptionRecord(StringBuilder stringBuilder, int routeIndex, int indent)
  {
    string pad = new(' ', indent);
    stringBuilder.AppendLine($"{pad}__unknownOption ??= __unknownOption_{routeIndex};");
    stringBuilder.AppendLine($"{pad}__unknownOptionForms.UnionWith(__optionForms_{routeIndex});");
  }

  private static string PositionalCaptureVar(ParameterDefinition parameterDefinition, int routeIndex)
  {
    if (parameterDefinition.HasTypeConstraint || parameterDefinition.IsCatchAll)
      return $"__{parameterDefinition.CamelCaseName}_{routeIndex}";

    return CSharpIdentifierUtils.BindingLocal(parameterDefinition.CamelCaseName);
  }

  private static string EmitOptionParsingWithIndexTracking(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    int requiredPositionalCount)
  {
    if (HasOptionGuard(routeDefinition))
      stringBuilder.AppendLine($"      bool __optionMissing_{routeIndex} = false;");

    bool hasRepeatedValue = EmitOptionScanSetup(stringBuilder, routeDefinition, routeIndex);
    StringBuilder conversionsStringBuilder = new();
    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      if (optionDefinition.IsFlag)
      {
        EmitFlagParsingWithIndexTracking(stringBuilder, optionDefinition, routeIndex, routeDefinition);
      }
      else if (optionDefinition.IsRepeated)
      {
        EmitRepeatedValueOptionParsingWithIndexTracking(stringBuilder, conversionsStringBuilder, optionDefinition, routeIndex, customConverters, routeDefinition);
      }
      else
      {
        EmitValueOptionParsingWithIndexTracking(stringBuilder, conversionsStringBuilder, optionDefinition, routeIndex, customConverters, routeDefinition);
      }
    }

    if (hasRepeatedValue)
      EmitGreedyPositionalGiveBack(stringBuilder, routeIndex, requiredPositionalCount.ToString(global::System.Globalization.CultureInfo.InvariantCulture), routeDefinition.HasEndOfOptions);

    return conversionsStringBuilder.ToString();
  }

  internal static bool EmitOptionScanSetup(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    EmitOptionFormsSet(stringBuilder, routeDefinition, routeIndex);

    stringBuilder.AppendLine($"      int __endOfOptions_{routeIndex} = global::System.Array.IndexOf(routeArgs, \"--\");");
    stringBuilder.AppendLine($"      if (__endOfOptions_{routeIndex} < 0) __endOfOptions_{routeIndex} = routeArgs.Length;");
    stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<int> __consumed_{routeIndex} = [];");

    bool hasRepeatedValue = routeDefinition.Options.Any(eachOptionDefinition => !eachOptionDefinition.IsFlag && eachOptionDefinition.IsRepeated);
    if (hasRepeatedValue)
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.List<int> __greedyRun_{routeIndex} = [];");
      stringBuilder.AppendLine($"      global::System.Collections.Generic.List<string>? __greedyList_{routeIndex} = null;");
      stringBuilder.AppendLine($"      int __greedyStart_{routeIndex} = 0;");
      stringBuilder.AppendLine($"      int __greedyKeep_{routeIndex} = 0;");
    }

    return hasRepeatedValue;
  }

  internal static void EmitGreedyPositionalGiveBack(
    StringBuilder stringBuilder,
    int routeIndex,
    string requiredPositionalCount,
    bool hasEndOfOptions)
  {
    stringBuilder.AppendLine($"      int __positionalHave_{routeIndex} = 0;");
    stringBuilder.AppendLine("      for (int __j = 0; __j < routeArgs.Length; __j++)");
    stringBuilder.AppendLine("      {");
    if (!hasEndOfOptions)
    {
      stringBuilder.AppendLine($"        if (__j == __endOfOptions_{routeIndex} && routeArgs[__j] == \"--\") continue;");
    }

    stringBuilder.AppendLine($"        if (__consumed_{routeIndex}.Contains(__j)) continue;");
    stringBuilder.AppendLine($"        if (__j < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__j]) && global::TimeWarp.Nuru.NuruUnknownOption.IsOptionLike(routeArgs[__j])) continue;");
    stringBuilder.AppendLine($"        __positionalHave_{routeIndex}++;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine($"      int __positionalDeficit_{routeIndex} = {requiredPositionalCount} - __positionalHave_{routeIndex};");
    stringBuilder.AppendLine($"      if (__positionalDeficit_{routeIndex} > 0 && __greedyList_{routeIndex} is not null)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        int __canReturn_{routeIndex} = __greedyRun_{routeIndex}.Count - __greedyKeep_{routeIndex};");
    stringBuilder.AppendLine($"        if (__canReturn_{routeIndex} > __positionalDeficit_{routeIndex}) __canReturn_{routeIndex} = __positionalDeficit_{routeIndex};");
    stringBuilder.AppendLine($"        if (__canReturn_{routeIndex} > 0)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine($"          __greedyList_{routeIndex}.RemoveRange(__greedyStart_{routeIndex} + __greedyRun_{routeIndex}.Count - __canReturn_{routeIndex}, __canReturn_{routeIndex});");
    stringBuilder.AppendLine($"          for (int __k = __greedyRun_{routeIndex}.Count - __canReturn_{routeIndex}; __k < __greedyRun_{routeIndex}.Count; __k++)");
    stringBuilder.AppendLine($"            __consumed_{routeIndex}.Remove(__greedyRun_{routeIndex}[__k]);");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
  }

  private static bool HasOptionGuard(RouteDefinition routeDefinition) =>
    routeDefinition.Options.Any(optionDefinition =>
    {
      if (optionDefinition.IsJsonValue)
        return false;

      if (optionDefinition.IsFlag)
        return !optionDefinition.IsOptional && !optionDefinition.IsFlagBound(routeDefinition);

      if (optionDefinition.IsRepeated)
        return !optionDefinition.ParameterIsOptional;

      return !optionDefinition.IsOptional || !optionDefinition.ParameterIsOptional;
    });

  private static void EmitOptionGuardSkip(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, string skipLabel)
  {
    if (HasOptionGuard(routeDefinition))
      stringBuilder.AppendLine($"      if (__optionMissing_{routeIndex}) goto {skipLabel};");
  }
}
