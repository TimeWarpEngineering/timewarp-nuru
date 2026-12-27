#region Purpose
// Type-name, collection, array conversion, and JSON member helpers for the route matcher.
#endregion

#region Design
// - A constraint with no array conversion (custom converters have none) is reported by NURU_S010; the
//   repeated-option array falls back to `string[]`.
// - Repeated-option enum conversion always emits `ElementType[]` so `IEnumerable<MyEnum>` parameters accept
//   it, with the same error output as a single enum option.
// - The enum element type is taken from the handler parameter after stripping nullable markers, array
//   suffixes and IEnumerable/IList/ICollection wrappers, so `EnumTypeConverter<T>` gets a scalar enum.
// - A JSON member is consumed with its value on argv so the after-match rejection, not the exact-length
//   check, answers.
// - The argv path has no `--json-args`, so a required JSON member is always missing there.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static string GetSimpleTypeName(string fullyQualifiedName) =>
    CustomConverterMatcher.SimpleTypeName(fullyQualifiedName);

  private static string GetTargetTypeFromConverterName(string converterTypeName) =>
    CustomConverterMatcher.TargetTypeFromConverterName(converterTypeName);

  private static void EmitRepeatedOptionTypeConversion(
    StringBuilder stringBuilder,
    OptionDefinition optionDefinition,
    string varName,
    string listVarName,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition routeDefinition)
  {
    if (UnknownTypeConstraintValidator.IsUnresolved(routeDefinition, optionDefinition, customConverters))
    {
      EmitUnresolvedOption(stringBuilder, routeDefinition, optionDefinition, varName, "string[]", $"{listVarName}.ToArray()");
      return;
    }

    string typeConstraint = optionDefinition.TypeConstraint ?? "";
    string baseType = typeConstraint.EndsWith('?', StringComparison.Ordinal) ? typeConstraint[..^1] : typeConstraint;
    string optionDisplay = optionDefinition.LongForm is not null ? $"--{optionDefinition.LongForm}" : $"-{optionDefinition.ShortForm}";

    if (!string.IsNullOrEmpty(baseType))
    {
      string errorStatement =
        $"app.WriteArgumentError($\"Error: Invalid value in option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");";
      bool converted = EmitBuiltInArrayConversion(
        stringBuilder,
        "      ",
        baseType,
        varName,
        listVarName,
        $"{listVarName}.Count",
        $"{listVarName}_i",
        $"{listVarName}_s",
        $"{listVarName}_parsed",
        errorStatement);
      if (converted)
        return;
    }

    string optionName = optionDefinition.LongForm ?? optionDefinition.ShortForm!;
    ParameterBinding? handlerParameterBinding = routeDefinition.HandlerDefinition.ParametersEquatableArray
      .FirstOrDefault(parameterBinding =>
        string.Equals(parameterBinding.SourceName, optionName, StringComparison.OrdinalIgnoreCase) &&
        parameterBinding.IsEnumType);

    if (handlerParameterBinding is not null)
    {
      EmitRepeatedOptionEnumTypeConversion(
        stringBuilder,
        optionDefinition,
        handlerParameterBinding.ParameterTypeName,
        varName,
        listVarName,
        routeIndex);
      return;
    }

    stringBuilder.AppendLine($"      string[] {varName} = {listVarName}.ToArray();");
  }

  private static void EmitRepeatedOptionEnumTypeConversion(
    StringBuilder stringBuilder,
    OptionDefinition optionDefinition,
    string parameterTypeName,
    string varName,
    string listVarName,
    int routeIndex)
  {
    string baseEnumType = GetEnumElementTypeName(parameterTypeName);
    string compoundName = CSharpIdentifierUtils.Bare(varName);
    string converterVarName = $"__enumConverter_{compoundName}_{routeIndex}";
    string tempVarName = $"__temp_{compoundName}_{routeIndex}";
    string optionDisplay = optionDefinition.LongForm is not null ? $"--{optionDefinition.LongForm}" : $"-{optionDefinition.ShortForm}";
    string indexVarName = $"__i_{compoundName}_{routeIndex}";

    stringBuilder.AppendLine($"      var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
    stringBuilder.AppendLine($"      {baseEnumType}[] {varName} = new {baseEnumType}[{listVarName}.Count];");
    stringBuilder.AppendLine($"      for (int {indexVarName} = 0; {indexVarName} < {listVarName}.Count; {indexVarName}++)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        if (!{converterVarName}.TryConvert({listVarName}[{indexVarName}], out object? {tempVarName}))");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{listVarName}[{indexVarName}]}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine($"        {varName}[{indexVarName}] = ({baseEnumType}){tempVarName}!;");
    stringBuilder.AppendLine("      }");
  }

  private static string GetEnumElementTypeName(string parameterTypeName)
  {
    string typeName = parameterTypeName;

    while (true)
    {
      if (typeName.EndsWith('?', StringComparison.Ordinal))
      {
        typeName = typeName[..^1];
        continue;
      }

      if (typeName.EndsWith("[]", StringComparison.Ordinal))
      {
        typeName = typeName[..^2];
        continue;
      }

      if (TryUnwrapCollectionTypeArgument(typeName, out string elementType))
      {
        typeName = elementType;
        continue;
      }

      break;
    }

    return typeName;
  }

  private static bool TryUnwrapCollectionTypeArgument(string typeName, out string elementType)
  {
    elementType = "";

    string[] prefixes =
    [
      "global::System.Collections.Generic.IEnumerable<",
      "global::System.Collections.Generic.IList<",
      "global::System.Collections.Generic.ICollection<",
      "System.Collections.Generic.IEnumerable<",
      "System.Collections.Generic.IList<",
      "System.Collections.Generic.ICollection<",
      "IEnumerable<",
      "IList<",
      "ICollection<"
    ];

    foreach (string prefix in prefixes)
    {
      if (typeName.StartsWith(prefix, StringComparison.Ordinal) && typeName.EndsWith('>', StringComparison.Ordinal))
      {
        elementType = typeName[prefix.Length..^1];
        return elementType.Length > 0;
      }
    }

    return false;
  }

  private static bool EmitBuiltInArrayConversion(
    StringBuilder stringBuilder,
    string indent,
    string baseType,
    string arrayVarName,
    string sourceVarName,
    string lengthExpression,
    string indexVarName,
    string itemVarName,
    string parsedVarName,
    string errorStatement)
  {
    string? clrType = BuiltInElementParse.GetClrType(baseType);
    if (clrType is null)
      return false;

    stringBuilder.AppendLine($"{indent}{clrType}[] {arrayVarName} = new {clrType}[{lengthExpression}];");
    stringBuilder.AppendLine($"{indent}for (int {indexVarName} = 0; {indexVarName} < {lengthExpression}; {indexVarName}++)");
    stringBuilder.AppendLine($"{indent}{{");
    stringBuilder.AppendLine($"{indent}  string {itemVarName} = {sourceVarName}[{indexVarName}];");
    BuiltInElementParse.TryEmit(stringBuilder, indent + "  ", baseType, itemVarName, parsedVarName, [errorStatement, "return 1;"]);
    stringBuilder.AppendLine($"{indent}  {arrayVarName}[{indexVarName}] = {parsedVarName};");
    stringBuilder.AppendLine($"{indent}}}");
    return true;
  }

  private static void EmitJsonMemberGuard(StringBuilder stringBuilder, OptionDefinition optionDefinition, string varName, int routeIndex)
  {
    string typeName = optionDefinition.ResolvedClrTypeName ?? "object";
    string initializer = optionDefinition.DefaultValueLiteral ?? "default!";
    string longForm = optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "value";
    string rejectedFlag = JsonArgvRejectedFlag(varName, routeIndex);
    stringBuilder.AppendLine($"      bool {rejectedFlag} = false;");
    stringBuilder.AppendLine($"      {typeName} {varName} = {initializer};");
    stringBuilder.AppendLine($"      for (int __i = 0; __i < __endOfOptions_{routeIndex}; __i++)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        if (routeArgs[__i] == \"--{longForm}\" || routeArgs[__i].StartsWith(\"--{longForm}=\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine($"          {rejectedFlag} = true;");
    stringBuilder.AppendLine($"          __consumed_{routeIndex}.Add(__i);");
    stringBuilder.AppendLine($"          if (routeArgs[__i] == \"--{longForm}\" && __i + 1 < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i + 1]))");
    stringBuilder.AppendLine($"            __consumed_{routeIndex}.Add(__i + 1);");
    stringBuilder.AppendLine("          break;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
  }

  private static void EmitJsonMemberAfterMatch(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      if (!optionDefinition.IsJsonValue)
        continue;

      string varName = GetOptionLocalName(optionDefinition);
      string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
      string longForm = optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "value";
      string rejectedFlag = JsonArgvRejectedFlag(escapedVarName, routeIndex);
      stringBuilder.AppendLine($"      if ({rejectedFlag})");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        await app.WriteBindErrorAsync(\"Error: --{longForm} is JSON. Pass it with --json-args.\", global::TimeWarp.Nuru.NuruBindErrorKind.InvalidValue, \"{longForm}\").ConfigureAwait(false);");
      stringBuilder.AppendLine("        return 1;");
      stringBuilder.AppendLine("      }");
      if (optionDefinition.CapabilityRequired == true)
      {
        stringBuilder.AppendLine($"      await app.WriteBindErrorAsync(\"Error: pass --{longForm} via --json-args.\", global::TimeWarp.Nuru.NuruBindErrorKind.MissingValue, \"{longForm}\").ConfigureAwait(false);");
        stringBuilder.AppendLine("      return 1;");
      }
    }
  }

  private static string JsonArgvRejectedFlag(string varName, int routeIndex)
  {
    if (varName.StartsWith('@', StringComparison.Ordinal))
      varName = varName[1..];

    return $"__jsonArgvRejected_{varName}_{routeIndex}";
  }

  internal static string GetOptionLocalName(OptionDefinition optionDefinition) =>
    optionDefinition.IsFlag
      ? ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "flag")
      : optionDefinition.ParameterName ?? ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "value");

  private static string ToCamelCase(string value) => CSharpIdentifierUtils.ToCamelCase(value);

  private static string EscapeXmlComment(string value)
  {
    return value
      .Replace("&", "&amp;", StringComparison.Ordinal)
      .Replace("<", "&lt;", StringComparison.Ordinal)
      .Replace(">", "&gt;", StringComparison.Ordinal);
  }
}
