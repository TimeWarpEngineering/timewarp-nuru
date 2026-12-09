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
//   final identifier, escaped if it is a keyword.
// - The trailing values of the rightmost greedy repeated-option run go back to unbound required positionals;
//   an optional positional adds nothing, and the run keeps one value when its element is required.
// - A match guard exists for an unbound discriminator flag, a required value option, an option whose value is
//   required when given, or a repeated option with a required element.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitUnknownOptionPrefixCheck(StringBuilder sb, int routeIndex, List<string> literalPrefix, string skipLabel)
  {
    if (literalPrefix.Count == 0)
      return;

    StringBuilder prefixCondition = new($"__positionalArgs_{routeIndex}.Length >= {literalPrefix.Count}");
    for (int i = 0; i < literalPrefix.Count; i++)
    {
      prefixCondition.Append($" && __positionalArgs_{routeIndex}[{i}] == \"{EmitterStringUtils.EscapeForStringLiteral(literalPrefix[i])}\"");
    }

    sb.AppendLine($"      if (__unknownOption_{routeIndex} is not null)");
    sb.AppendLine("      {");
    sb.AppendLine($"        if ({prefixCondition})");
    sb.AppendLine("        {");
    EmitUnknownOptionRecord(sb, routeIndex, indent: 10);
    sb.AppendLine("        }");
    sb.AppendLine($"        goto {skipLabel};");
    sb.AppendLine("      }");
  }

  private static void EmitUnknownOptionShapeCheck(
    StringBuilder sb,
    int routeIndex,
    int minPositionalArgs,
    bool exact,
    List<(int Index, string Value)> literalChecks,
    string skipLabel)
  {
    string Fits(string list)
    {
      StringBuilder condition = new($"{list}.Count >= {minPositionalArgs}");
      if (exact)
        condition.Append($" && {list}.Count == {minPositionalArgs}");
      foreach ((int index, string value) in literalChecks)
        condition.Append($" && {list}.Count > {index} && {list}[{index}] == \"{EmitterStringUtils.EscapeForStringLiteral(value)}\"");
      return condition.ToString();
    }

    sb.AppendLine($"      if (__unknownOption_{routeIndex} is not null)");
    sb.AppendLine("      {");
    sb.AppendLine($"        if (({Fits($"__positionalList_{routeIndex}")}) || ({Fits($"__positionalNoValues_{routeIndex}")}))");
    sb.AppendLine("        {");
    EmitUnknownOptionRecord(sb, routeIndex, indent: 10);
    sb.AppendLine("        }");
    sb.AppendLine($"        goto {skipLabel};");
    sb.AppendLine("      }");
  }

  private static List<(int Index, string Value)> GetPositionalLiteralChecks(RouteDefinition route, string[] prefixWords, bool includeSegmentLiterals)
  {
    List<(int Index, string Value)> checks = [];
    int positionalIndex = 0;
    foreach (string word in prefixWords)
      checks.Add((positionalIndex++, word));

    foreach (SegmentDefinition segment in route.Segments)
    {
      switch (segment)
      {
        case LiteralDefinition literal when includeSegmentLiterals:
          checks.Add((positionalIndex++, literal.Value));
          break;
        case ParameterDefinition param when param.IsCatchAll:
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

  private static void EmitUnknownOptionRecord(StringBuilder sb, int routeIndex, int indent)
  {
    string pad = new(' ', indent);
    sb.AppendLine($"{pad}__unknownOption ??= __unknownOption_{routeIndex};");
    sb.AppendLine($"{pad}__unknownOptionForms.UnionWith(__optionForms_{routeIndex});");
  }

  private static string PositionalCaptureVar(ParameterDefinition param, int routeIndex)
  {
    if (param.HasTypeConstraint || param.IsCatchAll)
      return $"__{param.CamelCaseName}_{routeIndex}";

    return CSharpIdentifierUtils.EscapeIfKeyword(param.CamelCaseName);
  }

  private static string EmitOptionParsingWithIndexTracking(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    int requiredPositionalCount)
  {
    if (HasOptionGuard(route))
      sb.AppendLine($"      bool __optionMissing_{routeIndex} = false;");

    bool hasRepeatedValue = route.Options.Any(option => !option.IsFlag && option.IsRepeated);
    if (hasRepeatedValue)
    {
      sb.AppendLine($"      global::System.Collections.Generic.List<int> __greedyRun_{routeIndex} = [];");
      sb.AppendLine($"      global::System.Collections.Generic.List<string>? __greedyList_{routeIndex} = null;");
      sb.AppendLine($"      int __greedyStart_{routeIndex} = 0;");
      sb.AppendLine($"      int __greedyKeep_{routeIndex} = 0;");
    }

    StringBuilder conversions = new();
    foreach (OptionDefinition option in route.Options)
    {
      if (option.IsFlag)
      {
        EmitFlagParsingWithIndexTracking(sb, option, routeIndex, route);
      }
      else if (option.IsRepeated)
      {
        EmitRepeatedValueOptionParsingWithIndexTracking(sb, conversions, option, routeIndex, customConverters, route);
      }
      else
      {
        EmitValueOptionParsingWithIndexTracking(sb, conversions, option, routeIndex, customConverters, route);
      }
    }

    if (hasRepeatedValue)
      EmitGreedyPositionalGiveBack(sb, routeIndex, requiredPositionalCount, route.HasEndOfOptions);

    return conversions.ToString();
  }

  private static void EmitGreedyPositionalGiveBack(
    StringBuilder sb,
    int routeIndex,
    int requiredPositionalCount,
    bool hasEndOfOptions)
  {
    sb.AppendLine($"      int __positionalHave_{routeIndex} = 0;");
    sb.AppendLine("      for (int __j = 0; __j < routeArgs.Length; __j++)");
    sb.AppendLine("      {");
    if (!hasEndOfOptions)
    {
      sb.AppendLine($"        if (__j == __endOfOptions_{routeIndex} && routeArgs[__j] == \"--\") continue;");
    }

    sb.AppendLine($"        if (__consumed_{routeIndex}.Contains(__j)) continue;");
    sb.AppendLine($"        if (__j < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__j]) && global::TimeWarp.Nuru.NuruUnknownOption.IsOptionLike(routeArgs[__j])) continue;");
    sb.AppendLine($"        __positionalHave_{routeIndex}++;");
    sb.AppendLine("      }");
    sb.AppendLine($"      int __positionalDeficit_{routeIndex} = {requiredPositionalCount} - __positionalHave_{routeIndex};");
    sb.AppendLine($"      if (__positionalDeficit_{routeIndex} > 0 && __greedyList_{routeIndex} is not null)");
    sb.AppendLine("      {");
    sb.AppendLine($"        int __canReturn_{routeIndex} = __greedyRun_{routeIndex}.Count - __greedyKeep_{routeIndex};");
    sb.AppendLine($"        if (__canReturn_{routeIndex} > __positionalDeficit_{routeIndex}) __canReturn_{routeIndex} = __positionalDeficit_{routeIndex};");
    sb.AppendLine($"        if (__canReturn_{routeIndex} > 0)");
    sb.AppendLine("        {");
    sb.AppendLine($"          __greedyList_{routeIndex}.RemoveRange(__greedyStart_{routeIndex} + __greedyRun_{routeIndex}.Count - __canReturn_{routeIndex}, __canReturn_{routeIndex});");
    sb.AppendLine($"          for (int __k = __greedyRun_{routeIndex}.Count - __canReturn_{routeIndex}; __k < __greedyRun_{routeIndex}.Count; __k++)");
    sb.AppendLine($"            __consumed_{routeIndex}.Remove(__greedyRun_{routeIndex}[__k]);");
    sb.AppendLine("        }");
    sb.AppendLine("      }");
  }

  private static bool HasOptionGuard(RouteDefinition route) =>
    route.Options.Any(option =>
    {
      if (option.IsJsonValue)
        return false;

      if (option.IsFlag)
        return !option.IsOptional && !option.IsFlagBound(route);

      if (option.IsRepeated)
        return !option.ParameterIsOptional;

      return !option.IsOptional || !option.ParameterIsOptional;
    });

  private static void EmitOptionGuardSkip(StringBuilder sb, RouteDefinition route, int routeIndex, string skipLabel)
  {
    if (HasOptionGuard(route))
      sb.AppendLine($"      if (__optionMissing_{routeIndex}) goto {skipLabel};");
  }
}
