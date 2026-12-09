#region Purpose
// Emits flag and value option parsing with index tracking.
#endregion

#region Design
// A flag means presence is true and does not consume the next token.
// A following positional keeps its own binding, including a boolean spelling such as 0 or false.
// --flag=true is not a flag form.
// A value option whose value is required skips when the flag is present and no value token was taken.
// The property default applies only when the option is absent. --opt= counts as a value.
// A repeated option takes every following non-option token after one space-separated flag.
// --opt=value stays one value. A bare repeated flag with a required element skips the route.
// The rightmost greedy run gives trailing values back to required non-catch-all positionals
// that are still unbound, and keeps one value when the element is required.
// An optional positional reserves nothing.
// When a required positional or a catch-all follows, an element with a built-in conversion
// stops the run at the first token that does not convert, and that token stays positional.
// A string element, or one with no built-in conversion, accepts every token. When a
// catch-all follows and no "--" stands before it, one flag takes one value so the
// catch-all still receives the rest. Repeat the flag for more values. A "--" before
// the catch-all keeps the greedy run. An element with a built-in conversion still
// takes every token that converts.
// - Every occurrence of a flag is consumed, so a repeated flag is not left as a positional.
// - An unbound, non-optional boolean flag acts as a route discriminator and must be present to match; bound
//   flags and explicitly optional flags (`--flag?`) stay optional.
// - A string constraint needs no conversion and takes the untyped path, which keeps a property default as the
//   raw initializer.
// - A space-separated option value is taken only when the next token exists, is before end-of-options, and is
//   not a defined option.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitFlagParsingWithIndexTracking(
    StringBuilder sb,
    OptionDefinition option,
    int routeIndex,
    RouteDefinition route)
  {
    string varName = ToCamelCase(option.LongForm ?? option.ShortForm ?? "flag");
    string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);

    string? longCheck = option.LongForm is not null ? $"routeArgs[__i] == \"--{option.LongForm}\"" : null;
    string? shortCheck = option.ShortForm is not null ? $"routeArgs[__i] == \"-{option.ShortForm}\"" : null;
    string condition = (longCheck, shortCheck) switch
    {
      (not null, not null) => $"{longCheck} || {shortCheck}",
      (not null, null) => longCheck,
      (null, not null) => shortCheck,
      _ => throw new InvalidOperationException("Option must have at least one form")
    };

    string flagInitializer = option.DefaultValueLiteral is "true" or "false" ? option.DefaultValueLiteral : "false";
    sb.AppendLine($"      bool {escapedVarName} = {flagInitializer};");
    sb.AppendLine($"      for (int __i = 0; __i < __endOfOptions_{routeIndex}; __i++)");
    sb.AppendLine("      {");
    sb.AppendLine($"        if ({condition})");
    sb.AppendLine("        {");
    sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
    sb.AppendLine($"          {escapedVarName} = true;");
    sb.AppendLine("        }");
    sb.AppendLine("      }");

    if (!option.IsOptional && !option.IsFlagBound(route))
    {
      sb.AppendLine($"      if (!{escapedVarName}) __optionMissing_{routeIndex} = true;");
    }
  }

  private static void EmitValueOptionParsingWithIndexTracking(
    StringBuilder sb,
    StringBuilder conversions,
    OptionDefinition option,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition route)
  {
    string varName = option.ParameterName ?? ToCamelCase(option.LongForm ?? option.ShortForm ?? "value");
    string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
    if (option.IsJsonValue)
    {
      EmitJsonMemberGuard(sb, option, escapedVarName, routeIndex);
      return;
    }

    string flagFoundVar = $"__{varName}_flagFound_{routeIndex}";

    string optionName = option.LongForm ?? option.ShortForm!;
    bool isEnumType = route.Handler.Parameters
      .Any(p => string.Equals(p.SourceName, optionName, StringComparison.OrdinalIgnoreCase) && p.IsEnumType);
    bool needsConversion = (option.TypeConstraint is not null && !TypeConversionMap.IsStringConstraint(option.TypeConstraint)) || isEnumType;
    string rawVarName = needsConversion ? $"__{varName}_raw" : escapedVarName;

    sb.AppendLine($"      bool {flagFoundVar} = false;");
    string valueTakenVar = $"__{varName}_valueTaken_{routeIndex}";
    sb.AppendLine($"      bool {valueTakenVar} = false;");
    string rawInitializer = !needsConversion && option.DefaultValueLiteral is not null
      ? option.DefaultValueLiteral
      : "null";
    sb.AppendLine($"      string? {rawVarName} = {rawInitializer};");
    sb.AppendLine($"      for (int __i = 0; __i < __endOfOptions_{routeIndex}; __i++)");
    sb.AppendLine("      {");

    if (option.LongForm is not null)
    {
      sb.AppendLine($"        if (routeArgs[__i].StartsWith(\"--{option.LongForm}=\", global::System.StringComparison.Ordinal))");
      sb.AppendLine("        {");
      sb.AppendLine($"          {flagFoundVar} = true;");
      sb.AppendLine($"          {valueTakenVar} = true;");
      sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
      sb.AppendLine($"          {rawVarName} = routeArgs[__i].Substring({3 + option.LongForm.Length});");
      sb.AppendLine("          break;");
      sb.AppendLine("        }");
    }

    if (option.ShortForm is not null)
    {
      sb.AppendLine($"        if (routeArgs[__i].StartsWith(\"-{option.ShortForm}=\", global::System.StringComparison.Ordinal))");
      sb.AppendLine("        {");
      sb.AppendLine($"          {flagFoundVar} = true;");
      sb.AppendLine($"          {valueTakenVar} = true;");
      sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
      sb.AppendLine($"          {rawVarName} = routeArgs[__i].Substring({2 + option.ShortForm.Length});");
      sb.AppendLine("          break;");
      sb.AppendLine("        }");
    }

    string? longCheckValue = option.LongForm is not null ? $"routeArgs[__i] == \"--{option.LongForm}\"" : null;
    string? shortCheckValue = option.ShortForm is not null ? $"routeArgs[__i] == \"-{option.ShortForm}\"" : null;
    string conditionValue = (longCheckValue, shortCheckValue) switch
    {
      (not null, not null) => $"{longCheckValue} || {shortCheckValue}",
      (not null, null) => longCheckValue,
      (null, not null) => shortCheckValue,
      _ => throw new InvalidOperationException("Option must have at least one form")
    };

    sb.AppendLine($"        if ({conditionValue})");
    sb.AppendLine("        {");
    sb.AppendLine($"          {flagFoundVar} = true;");
    sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
    sb.AppendLine("          // Check if next arg exists, is before end-of-options, and is NOT a defined option");
    sb.AppendLine($"          if (__i + 1 < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i + 1]))");
    sb.AppendLine("          {");
    sb.AppendLine($"            {rawVarName} = routeArgs[__i + 1];");
    sb.AppendLine($"            {valueTakenVar} = true;");
    sb.AppendLine($"            __consumed_{routeIndex}.Add(__i + 1);");
    sb.AppendLine("          }");
    sb.AppendLine("          break;");
    sb.AppendLine("        }");
    sb.AppendLine("      }");

    if (!option.IsOptional)
      sb.AppendLine($"      if (!{flagFoundVar}) __optionMissing_{routeIndex} = true;");

    if (!option.ParameterIsOptional)
      sb.AppendLine($"      if ({flagFoundVar} && !{valueTakenVar}) __optionMissing_{routeIndex} = true;");

    if (needsConversion)
    {
      EmitOptionTypeConversion(conversions, option, escapedVarName, rawVarName, routeIndex, customConverters, route);
    }
  }

  private static void EmitRepeatedValueOptionParsingWithIndexTracking(
    StringBuilder sb,
    StringBuilder conversions,
    OptionDefinition option,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition route)
  {
    string varName = option.ParameterName ?? ToCamelCase(option.LongForm ?? option.ShortForm ?? "value");
    string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
    string listVarName = $"__{varName}_list_{routeIndex}";

    sb.AppendLine($"      global::System.Collections.Generic.List<string> {listVarName} = [];");
    sb.AppendLine($"      for (int __i = 0; __i < __endOfOptions_{routeIndex}; __i++)");
    sb.AppendLine("      {");

    if (option.LongForm is not null)
    {
      sb.AppendLine($"        if (routeArgs[__i].StartsWith(\"--{option.LongForm}=\", global::System.StringComparison.Ordinal))");
      sb.AppendLine("        {");
      sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
      sb.AppendLine($"          {listVarName}.Add(routeArgs[__i].Substring({3 + option.LongForm.Length}));");
      sb.AppendLine("          continue;");
      sb.AppendLine("        }");
    }

    if (option.ShortForm is not null)
    {
      sb.AppendLine($"        if (routeArgs[__i].StartsWith(\"-{option.ShortForm}=\", global::System.StringComparison.Ordinal))");
      sb.AppendLine("        {");
      sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
      sb.AppendLine($"          {listVarName}.Add(routeArgs[__i].Substring({2 + option.ShortForm.Length}));");
      sb.AppendLine("          continue;");
      sb.AppendLine("        }");
    }

    string? longCheckRepeated = option.LongForm is not null ? $"routeArgs[__i] == \"--{option.LongForm}\"" : null;
    string? shortCheckRepeated = option.ShortForm is not null ? $"routeArgs[__i] == \"-{option.ShortForm}\"" : null;
    string conditionRepeated = (longCheckRepeated, shortCheckRepeated) switch
    {
      (not null, not null) => $"{longCheckRepeated} || {shortCheckRepeated}",
      (not null, null) => longCheckRepeated,
      (null, not null) => shortCheckRepeated,
      _ => throw new InvalidOperationException("Option must have at least one form")
    };

    bool leaveUnparsed = route.Parameters.Any(parameter => parameter.IsCatchAll || !parameter.IsOptional);
    string? accepts = leaveUnparsed ? RepeatedElementAccepts(option) : null;
    int keep = option.ParameterIsOptional ? 0 : 1;
    bool oneValue = TakesOneValueBeforeCatchAll(route, accepts);
    string takeLoop = oneValue ? "if" : "while";

    sb.AppendLine($"        if ({conditionRepeated})");
    sb.AppendLine("        {");
    sb.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
    sb.AppendLine("          bool __tookValue = false;");
    sb.AppendLine("          bool __trackRun = false;");
    if (oneValue)
      sb.AppendLine("          // One value. A catch-all follows and no \"--\" stands before it.");
    else
      sb.AppendLine("          // Take every following non-option token. --opt=value above stays one value.");
    sb.AppendLine($"          {takeLoop} (__i + 1 < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i + 1]) && !global::TimeWarp.Nuru.NuruUnknownOption.IsOptionLike(routeArgs[__i + 1]))");
    sb.AppendLine("          {");
    if (accepts is not null)
      sb.AppendLine($"            if (!({accepts})) break;");
    sb.AppendLine("            if (!__trackRun)");
    sb.AppendLine("            {");
    sb.AppendLine($"              if (__greedyRun_{routeIndex}.Count == 0 || __i + 1 > __greedyRun_{routeIndex}[__greedyRun_{routeIndex}.Count - 1])");
    sb.AppendLine("              {");
    sb.AppendLine($"                __greedyList_{routeIndex} = {listVarName};");
    sb.AppendLine($"                __greedyStart_{routeIndex} = {listVarName}.Count;");
    sb.AppendLine($"                __greedyKeep_{routeIndex} = {keep};");
    sb.AppendLine($"                __greedyRun_{routeIndex}.Clear();");
    sb.AppendLine("                __trackRun = true;");
    sb.AppendLine("              }");
    sb.AppendLine("            }");
    sb.AppendLine($"            {listVarName}.Add(routeArgs[__i + 1]);");
    sb.AppendLine($"            __consumed_{routeIndex}.Add(__i + 1);");
    sb.AppendLine($"            if (__trackRun) __greedyRun_{routeIndex}.Add(__i + 1);");
    sb.AppendLine("            __i++;");
    sb.AppendLine("            __tookValue = true;");
    sb.AppendLine("          }");
    if (!option.ParameterIsOptional)
      sb.AppendLine("          if (!__tookValue) __optionMissing_" + routeIndex + " = true;");
    sb.AppendLine("        }");
    sb.AppendLine("      }");

    EmitRepeatedOptionTypeConversion(conversions, option, escapedVarName, listVarName, routeIndex, customConverters, route);
  }

  private static bool TakesOneValueBeforeCatchAll(RouteDefinition route, string? accepts)
  {
    if (accepts is not null)
      return false;

    bool separatorBeforeCatchAll = false;
    foreach (SegmentDefinition segment in route.Segments)
    {
      if (segment is EndOfOptionsSeparatorDefinition)
      {
        separatorBeforeCatchAll = true;
        continue;
      }

      if (segment is ParameterDefinition parameter && parameter.IsCatchAll)
        return !separatorBeforeCatchAll;
    }

    return false;
  }

  private static string? RepeatedElementAccepts(OptionDefinition option)
  {
    string typeConstraint = option.TypeConstraint ?? "";
    if (typeConstraint.Length == 0)
      return null;

    string baseType = typeConstraint.EndsWith('?', StringComparison.Ordinal)
      ? typeConstraint[..^1]
      : typeConstraint;
    if (baseType.Length == 0 || baseType.Equals("string", StringComparison.OrdinalIgnoreCase))
      return null;

    if (baseType.Equals("char", StringComparison.OrdinalIgnoreCase))
      return "routeArgs[__i + 1].Length == 1";

    return TypeConversionMap.GetBuiltInTryConversion(baseType, "routeArgs[__i + 1]", "_")?.TryParseCondition;
  }
}
