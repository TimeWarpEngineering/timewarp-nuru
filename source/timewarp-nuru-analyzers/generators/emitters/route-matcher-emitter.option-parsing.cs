#region Purpose
// Emits flag and value option parsing with index tracking.
#endregion

#region Design
// Both binders scan the same tokens. The normal matcher needs no presence bit for lists.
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
    StringBuilder stringBuilder,
    OptionDefinition optionDefinition,
    int routeIndex,
    RouteDefinition routeDefinition)
  {
    string varName = GetOptionLocalName(optionDefinition);
    string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);

    string flagInitializer = optionDefinition.DefaultValueLiteral is "true" or "false" ? optionDefinition.DefaultValueLiteral : "false";
    stringBuilder.AppendLine($"      bool {escapedVarName} = {flagInitializer};");
    EmitOptionScan(stringBuilder, routeDefinition, optionDefinition, routeIndex, escapedVarName, null);

    if (!optionDefinition.IsOptional && !optionDefinition.IsFlagBound(routeDefinition))
    {
      stringBuilder.AppendLine($"      if (!{escapedVarName}) __optionMissing_{routeIndex} = true;");
    }
  }

  private static void EmitValueOptionParsingWithIndexTracking(
    StringBuilder stringBuilder,
    StringBuilder conversionsStringBuilder,
    OptionDefinition optionDefinition,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition routeDefinition)
  {
    string varName = GetOptionLocalName(optionDefinition);
    string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
    if (optionDefinition.IsJsonValue)
    {
      EmitJsonMemberGuard(stringBuilder, optionDefinition, escapedVarName, routeIndex);
      return;
    }

    string flagFoundVar = $"__{varName}_flagFound_{routeIndex}";

    string optionName = optionDefinition.LongForm ?? optionDefinition.ShortForm!;
    bool isEnumType = routeDefinition.HandlerDefinition.ParametersEquatableArray
      .Any(parameterBinding => string.Equals(parameterBinding.SourceName, optionName, StringComparison.OrdinalIgnoreCase) && parameterBinding.IsEnumType);
    bool needsConversion = (optionDefinition.TypeConstraint is not null && !TypeConversionMap.IsStringConstraint(optionDefinition.TypeConstraint)) || isEnumType;
    string rawVarName = needsConversion ? $"__{varName}_raw" : escapedVarName;

    stringBuilder.AppendLine($"      bool {flagFoundVar} = false;");
    string rawInitializer = !needsConversion && optionDefinition.DefaultValueLiteral is not null
      ? optionDefinition.DefaultValueLiteral
      : "null";
    stringBuilder.AppendLine($"      string? {rawVarName} = {rawInitializer};");
    EmitOptionScan(stringBuilder, routeDefinition, optionDefinition, routeIndex, flagFoundVar, rawVarName);

    if (!optionDefinition.IsOptional)
      stringBuilder.AppendLine($"      if (!{flagFoundVar}) __optionMissing_{routeIndex} = true;");

    if (needsConversion)
    {
      EmitOptionTypeConversion(conversionsStringBuilder, optionDefinition, escapedVarName, rawVarName, routeIndex, customConverters, routeDefinition);
    }
  }

  private static void EmitRepeatedValueOptionParsingWithIndexTracking(
    StringBuilder stringBuilder,
    StringBuilder conversionsStringBuilder,
    OptionDefinition optionDefinition,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition routeDefinition)
  {
    string varName = GetOptionLocalName(optionDefinition);
    string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
    string listVarName = $"__{varName}_list_{routeIndex}";

    stringBuilder.AppendLine($"      global::System.Collections.Generic.List<string> {listVarName} = [];");
    EmitOptionScan(stringBuilder, routeDefinition, optionDefinition, routeIndex, null, listVarName);

    EmitRepeatedOptionTypeConversion(conversionsStringBuilder, optionDefinition, escapedVarName, listVarName, routeIndex, customConverters, routeDefinition);
  }

  internal static void EmitOptionScan(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    OptionDefinition optionDefinition,
    int routeIndex,
    string? found,
    string? value,
    string? missing = null)
  {
    List<string> forms = [];
    if (optionDefinition.LongForm is not null)
      forms.Add("--" + optionDefinition.LongForm);
    if (optionDefinition.ShortForm is not null)
      forms.Add("-" + optionDefinition.ShortForm);

    bool repeated = optionDefinition.IsRepeated && !optionDefinition.IsFlag;
    string condition = string.Join(" || ", forms.Select(form => $"routeArgs[__i] == \"{form}\""));
    string onMissing = missing ?? $"__optionMissing_{routeIndex} = true;";
    stringBuilder.AppendLine($"      for (int __i = 0; __i < __endOfOptions_{routeIndex}; __i++)");
    stringBuilder.AppendLine("      {");
    if (!optionDefinition.IsFlag)
    {
      foreach (string form in forms)
      {
        string token = $"routeArgs[__i].Substring({form.Length + 1})";
        stringBuilder.AppendLine($"        if (routeArgs[__i].StartsWith(\"{form}=\", global::System.StringComparison.Ordinal))");
        stringBuilder.AppendLine("        {");
        if (found is not null)
          stringBuilder.AppendLine($"          {found} = true;");
        stringBuilder.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
        stringBuilder.AppendLine(repeated ? $"          {value}.Add({token});" : $"          {value} = {token};");
        stringBuilder.AppendLine(repeated ? "          continue;" : "          break;");
        stringBuilder.AppendLine("        }");
      }
    }

    stringBuilder.AppendLine($"        if ({condition})");
    stringBuilder.AppendLine("        {");
    if (found is not null)
      stringBuilder.AppendLine($"          {found} = true;");
    stringBuilder.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
    if (repeated)
    {
      EmitRepeatedRun(stringBuilder, routeDefinition, optionDefinition, routeIndex, value!, onMissing);
    }
    else if (!optionDefinition.IsFlag)
    {
      stringBuilder.AppendLine($"          if (__i + 1 < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i + 1]))");
      stringBuilder.AppendLine("          {");
      stringBuilder.AppendLine($"            {value} = routeArgs[__i + 1];");
      stringBuilder.AppendLine($"            __consumed_{routeIndex}.Add(__i + 1);");
      stringBuilder.AppendLine("          }");
      if (!optionDefinition.ParameterIsOptional && onMissing.Length > 0)
        stringBuilder.AppendLine($"          else {{ {onMissing} }}");
      stringBuilder.AppendLine("          break;");
    }

    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
  }

  private static void EmitRepeatedRun(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    OptionDefinition optionDefinition,
    int routeIndex,
    string value,
    string onMissing)
  {
    bool leaveUnparsed = routeDefinition.Parameters.Any(parameterDefinition => parameterDefinition.IsCatchAll || !parameterDefinition.IsOptional);
    string? accepts = leaveUnparsed ? RepeatedElementAccepts(optionDefinition) : null;
    int keep = optionDefinition.ParameterIsOptional ? 0 : 1;
    bool oneValue = TakesOneValueBeforeCatchAll(routeDefinition, accepts);
    string takeLoop = oneValue ? "if" : "while";

    stringBuilder.AppendLine("          bool __tookValue = false;");
    stringBuilder.AppendLine("          bool __trackRun = false;");
    if (oneValue)
      stringBuilder.AppendLine("          // One value. A catch-all follows and no \"--\" stands before it.");
    else
      stringBuilder.AppendLine("          // Take every following non-option token. --opt=value above stays one value.");
    stringBuilder.AppendLine($"          {takeLoop} (__i + 1 < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i + 1]) && !global::TimeWarp.Nuru.NuruUnknownOption.IsOptionLike(routeArgs[__i + 1]))");
    stringBuilder.AppendLine("          {");
    if (accepts is not null)
      stringBuilder.AppendLine($"            if (!({accepts})) break;");
    stringBuilder.AppendLine("            if (!__trackRun)");
    stringBuilder.AppendLine("            {");
    stringBuilder.AppendLine($"              if (__greedyRun_{routeIndex}.Count == 0 || __i + 1 > __greedyRun_{routeIndex}[__greedyRun_{routeIndex}.Count - 1])");
    stringBuilder.AppendLine("              {");
    stringBuilder.AppendLine($"                __greedyList_{routeIndex} = {value};");
    stringBuilder.AppendLine($"                __greedyStart_{routeIndex} = {value}.Count;");
    stringBuilder.AppendLine($"                __greedyKeep_{routeIndex} = {keep};");
    stringBuilder.AppendLine($"                __greedyRun_{routeIndex}.Clear();");
    stringBuilder.AppendLine("                __trackRun = true;");
    stringBuilder.AppendLine("              }");
    stringBuilder.AppendLine("            }");
    stringBuilder.AppendLine($"            {value}.Add(routeArgs[__i + 1]);");
    stringBuilder.AppendLine($"            __consumed_{routeIndex}.Add(__i + 1);");
    stringBuilder.AppendLine($"            if (__trackRun) __greedyRun_{routeIndex}.Add(__i + 1);");
    stringBuilder.AppendLine("            __i++;");
    stringBuilder.AppendLine("            __tookValue = true;");
    stringBuilder.AppendLine("          }");
    if (!optionDefinition.ParameterIsOptional)
      stringBuilder.AppendLine($"          if (!__tookValue) {{ {onMissing} }}");
  }

  private static bool TakesOneValueBeforeCatchAll(RouteDefinition routeDefinition, string? accepts)
  {
    if (accepts is not null)
      return false;

    bool separatorBeforeCatchAll = false;
    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      if (segmentDefinition is EndOfOptionsSeparatorDefinition)
      {
        separatorBeforeCatchAll = true;
        continue;
      }

      if (segmentDefinition is ParameterDefinition parameterDefinition && parameterDefinition.IsCatchAll)
        return !separatorBeforeCatchAll;
    }

    return false;
  }

  private static string? RepeatedElementAccepts(OptionDefinition optionDefinition)
  {
    string typeConstraint = optionDefinition.TypeConstraint ?? "";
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
