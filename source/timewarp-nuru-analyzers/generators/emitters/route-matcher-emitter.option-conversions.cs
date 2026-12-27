#region Purpose
// Emits option value type conversions for routes.
#endregion

#region Design
// - A constraint with no conversion is reported by NURU_S010; the value is still declared so the generated
//   output compiles.
// - A variable named `@type` must not take a suffix such as `@type_0`, which does not compile.
// - Uri, FileInfo and DirectoryInfo have no TryParse: Uri uses `TryCreate`; the others use their constructor
//   in try/catch.
// - An optional option value or one with a default keeps the default and errors only when a provided value is
//   invalid.
// - Enum conversion strips the nullable suffix because `EnumTypeConverter<T>` needs the non-nullable type;
//   omission keeps the initializer (null when there is none).
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitOptionTypeConversion(
    StringBuilder stringBuilder,
    OptionDefinition optionDefinition,
    string varName,
    string rawVarName,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition routeDefinition)
  {
    if (UnknownTypeConstraintValidator.IsUnresolved(routeDefinition, optionDefinition, customConverters))
    {
      EmitUnresolvedOption(stringBuilder, routeDefinition, optionDefinition, varName, "string?", rawVarName);
      return;
    }

    string typeConstraint = optionDefinition.TypeConstraint ?? "";
    string baseType = typeConstraint.EndsWith('?', StringComparison.Ordinal) ? typeConstraint[..^1] : typeConstraint;
    string optionDisplay = optionDefinition.LongForm is not null ? $"--{optionDefinition.LongForm}" : $"-{optionDefinition.ShortForm}";
    string compoundName = CSharpIdentifierUtils.Bare(varName);

    bool isNullableValueType = typeConstraint.EndsWith('?', StringComparison.Ordinal);
    (string ClrType, string TryParseCondition)? conversion = TypeConversionMap.GetBuiltInTryConversion(baseType, rawVarName, varName);

    if (conversion is var (clrType, tryParseCondition))
    {
      if (isNullableValueType || optionDefinition.DefaultValueLiteral is "null")
      {
        string tempVarName = $"__{compoundName}_parsed_{routeIndex}";
        stringBuilder.AppendLine($"      {clrType}? {varName} = {optionDefinition.DefaultValueLiteral ?? "null"};");
        stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
        stringBuilder.AppendLine("      {");
        string tryParseWithTemp = TypeConversionMap.GetBuiltInTryConversion(baseType, rawVarName, tempVarName)!.Value.TryParseCondition;
        stringBuilder.AppendLine($"        {clrType} {tempVarName};");
        stringBuilder.AppendLine($"        if ({tryParseWithTemp})");
        stringBuilder.AppendLine("        {");
        stringBuilder.AppendLine($"          {varName} = {tempVarName};");
        stringBuilder.AppendLine("        }");
        stringBuilder.AppendLine("        else");
        stringBuilder.AppendLine("        {");
        stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");");
        stringBuilder.AppendLine("          return 1;");
        stringBuilder.AppendLine("        }");
        stringBuilder.AppendLine("      }");
      }
      else
      {
        string defaultValue = optionDefinition.DefaultValueLiteral ?? "default";

        if (optionDefinition.ParameterIsOptional || optionDefinition.DefaultValueLiteral is not null)
        {
          stringBuilder.AppendLine($"      {clrType} {varName} = {defaultValue};");
          stringBuilder.AppendLine($"      if ({rawVarName} is not null && !{tryParseCondition})");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
        }
        else
        {
          stringBuilder.AppendLine($"      {clrType} {varName} = default;");
          stringBuilder.AppendLine($"      if ({rawVarName} is not null && !{tryParseCondition})");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
        }
      }
    }
    else
    {
      if (baseType.Equals("uri", StringComparison.OrdinalIgnoreCase))
      {
        if (optionDefinition.ParameterIsOptional)
        {
          string tempVarName = $"__{compoundName}_parsed_{routeIndex}";
          stringBuilder.AppendLine($"      global::System.Uri? {varName} = null;");
          stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        if (!global::System.Uri.TryCreate({rawVarName}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? {tempVarName}))");
          stringBuilder.AppendLine("        {");
          stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: Uri\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("          return 1;");
          stringBuilder.AppendLine("        }");
          stringBuilder.AppendLine($"        {varName} = {tempVarName};");
          stringBuilder.AppendLine("      }");
        }
        else
        {
          stringBuilder.AppendLine($"      global::System.Uri? {varName} = null;");
          stringBuilder.AppendLine($"      if ({rawVarName} is not null && !global::System.Uri.TryCreate({rawVarName}, global::System.UriKind.RelativeOrAbsolute, out {varName}))");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: Uri\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
        }

        return;
      }

      if (baseType.Equals("fileinfo", StringComparison.OrdinalIgnoreCase))
      {
        if (optionDefinition.ParameterIsOptional)
        {
          stringBuilder.AppendLine($"      global::System.IO.FileInfo? {varName} = null;");
          stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine("        try");
          stringBuilder.AppendLine("        {");
          stringBuilder.AppendLine($"          {varName} = new global::System.IO.FileInfo({rawVarName});");
          stringBuilder.AppendLine("        }");
          stringBuilder.AppendLine("        catch (global::System.Exception)");
          stringBuilder.AppendLine("        {");
          stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: FileInfo\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("          return 1;");
          stringBuilder.AppendLine("        }");
          stringBuilder.AppendLine("      }");
        }
        else
        {
          stringBuilder.AppendLine($"      global::System.IO.FileInfo? {varName} = null;");
          stringBuilder.AppendLine($"      if ({rawVarName} is null)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Missing value for option '{optionDisplay}'. Expected: FileInfo\", global::TimeWarp.Nuru.NuruBindErrorKind.MissingValue, \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
          stringBuilder.AppendLine("      try");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        {varName} = new global::System.IO.FileInfo({rawVarName});");
          stringBuilder.AppendLine("      }");
          stringBuilder.AppendLine("      catch (global::System.Exception)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: FileInfo\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
        }

        return;
      }

      if (baseType.Equals("directoryinfo", StringComparison.OrdinalIgnoreCase))
      {
        if (optionDefinition.ParameterIsOptional)
        {
          stringBuilder.AppendLine($"      global::System.IO.DirectoryInfo? {varName} = null;");
          stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine("        try");
          stringBuilder.AppendLine("        {");
          stringBuilder.AppendLine($"          {varName} = new global::System.IO.DirectoryInfo({rawVarName});");
          stringBuilder.AppendLine("        }");
          stringBuilder.AppendLine("        catch (global::System.Exception)");
          stringBuilder.AppendLine("        {");
          stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: DirectoryInfo\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("          return 1;");
          stringBuilder.AppendLine("        }");
          stringBuilder.AppendLine("      }");
        }
        else
        {
          stringBuilder.AppendLine($"      global::System.IO.DirectoryInfo? {varName} = null;");
          stringBuilder.AppendLine($"      if ({rawVarName} is null)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Missing value for option '{optionDisplay}'. Expected: DirectoryInfo\", global::TimeWarp.Nuru.NuruBindErrorKind.MissingValue, \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
          stringBuilder.AppendLine("      try");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        {varName} = new global::System.IO.DirectoryInfo({rawVarName});");
          stringBuilder.AppendLine("      }");
          stringBuilder.AppendLine("      catch (global::System.Exception)");
          stringBuilder.AppendLine("      {");
          stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: DirectoryInfo\", \"{optionDisplay}\");");
          stringBuilder.AppendLine("        return 1;");
          stringBuilder.AppendLine("      }");
        }

        return;
      }

      CustomConverterDefinition? customConverterDefinition = CustomConverterMatcher.Find(baseType, customConverters);

      if (customConverterDefinition is not null)
      {
        EmitOptionCustomTypeConversion(stringBuilder, optionDefinition, customConverterDefinition, varName, rawVarName, routeIndex);
      }
      else
      {
        string optionName = optionDefinition.LongForm ?? optionDefinition.ShortForm!;
        ParameterBinding? handlerParameterBinding = routeDefinition.HandlerDefinition.ParametersEquatableArray
          .FirstOrDefault(parameterBinding =>
            string.Equals(parameterBinding.SourceName, optionName, StringComparison.OrdinalIgnoreCase) &&
            parameterBinding.IsEnumType);

        if (handlerParameterBinding is not null)
        {
          EmitOptionEnumTypeConversion(stringBuilder, optionDefinition, handlerParameterBinding.ParameterTypeName, varName, rawVarName, routeIndex);
        }
        else
        {
          stringBuilder.AppendLine(
            $"      string? {varName} = {rawVarName};");
        }
      }
    }
  }

  private static void EmitOptionCustomTypeConversion(
    StringBuilder stringBuilder,
    OptionDefinition optionDefinition,
    CustomConverterDefinition customConverterDefinition,
    string varName,
    string rawVarName,
    int routeIndex)
  {
    string compoundName = CSharpIdentifierUtils.Bare(varName);
    string converterVarName = $"__converter_{compoundName}_{routeIndex}";
    string tempVarName = $"__temp_{compoundName}_{routeIndex}";

    string targetType = !string.IsNullOrEmpty(customConverterDefinition.TargetTypeName)
      ? customConverterDefinition.TargetTypeName
      : $"global::{GetTargetTypeFromConverterName(customConverterDefinition.ConverterTypeName)}";

    if (optionDefinition.ParameterIsOptional || optionDefinition.DefaultValueLiteral is "null")
    {
      stringBuilder.AppendLine($"      {targetType}? {varName} = {optionDefinition.DefaultValueLiteral ?? "null"};");
      stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        var {converterVarName} = new {customConverterDefinition.ConverterTypeName}();");
      stringBuilder.AppendLine($"        if (!{converterVarName}.TryConvert({rawVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid {targetType} value for option '{optionDefinition.LongForm ?? optionDefinition.ShortForm}': '{{{rawVarName}}}'\", \"{optionDefinition.LongForm ?? optionDefinition.ShortForm}\");");
      stringBuilder.AppendLine("          return 1;");
      stringBuilder.AppendLine("        }");
      stringBuilder.AppendLine($"        {varName} = ({targetType}){tempVarName}!;");
      stringBuilder.AppendLine("      }");
    }
    else
    {
      stringBuilder.AppendLine($"      var {converterVarName} = new {customConverterDefinition.ConverterTypeName}();");
      stringBuilder.AppendLine($"      object? {tempVarName} = null;");
      stringBuilder.AppendLine($"      if ({rawVarName} is not null && !{converterVarName}.TryConvert({rawVarName}, out {tempVarName}))");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid {targetType} value for option '{optionDefinition.LongForm ?? optionDefinition.ShortForm}': '{{{rawVarName}}}'\", \"{optionDefinition.LongForm ?? optionDefinition.ShortForm}\");");
      stringBuilder.AppendLine("        return 1;");
      stringBuilder.AppendLine("      }");
      stringBuilder.AppendLine($"      {targetType} {varName} = {tempVarName} is not null ? ({targetType}){tempVarName} : {optionDefinition.DefaultValueLiteral ?? "default"};");
    }
  }

  private static void EmitOptionEnumTypeConversion(
    StringBuilder stringBuilder,
    OptionDefinition optionDefinition,
    string enumTypeName,
    string varName,
    string rawVarName,
    int routeIndex)
  {
    string compoundName = CSharpIdentifierUtils.Bare(varName);
    string converterVarName = $"__enumConverter_{compoundName}_{routeIndex}";
    string tempVarName = $"__temp_{compoundName}_{routeIndex}";
    string optionDisplay = optionDefinition.LongForm is not null ? $"--{optionDefinition.LongForm}" : $"-{optionDefinition.ShortForm}";

    string baseEnumType = enumTypeName.EndsWith('?', StringComparison.Ordinal) ? enumTypeName[..^1] : enumTypeName;

    if (optionDefinition.ParameterIsOptional || optionDefinition.DefaultValueLiteral is "null")
    {
      stringBuilder.AppendLine($"      {baseEnumType}? {varName} = {optionDefinition.DefaultValueLiteral ?? "null"};");
      stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
      stringBuilder.AppendLine($"        if (!{converterVarName}.TryConvert({rawVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
      stringBuilder.AppendLine("          return 1;");
      stringBuilder.AppendLine("        }");
      stringBuilder.AppendLine($"        {varName} = ({baseEnumType}){tempVarName}!;");
      stringBuilder.AppendLine("      }");
    }
    else if (optionDefinition.DefaultValueLiteral is not null)
    {
      stringBuilder.AppendLine($"      {baseEnumType} {varName} = {optionDefinition.DefaultValueLiteral};");
      stringBuilder.AppendLine($"      if ({rawVarName} is not null)");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
      stringBuilder.AppendLine($"        if (!{converterVarName}.TryConvert({rawVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
      stringBuilder.AppendLine("          return 1;");
      stringBuilder.AppendLine("        }");
      stringBuilder.AppendLine($"        {varName} = ({baseEnumType}){tempVarName}!;");
      stringBuilder.AppendLine("      }");
    }
    else
    {
      stringBuilder.AppendLine($"      var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
      stringBuilder.AppendLine($"      object? {tempVarName} = null;");
      stringBuilder.AppendLine($"      if ({rawVarName} is not null && !{converterVarName}.TryConvert({rawVarName}, out {tempVarName}))");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
      stringBuilder.AppendLine("        return 1;");
      stringBuilder.AppendLine("      }");
      stringBuilder.AppendLine($"      {baseEnumType} {varName} = {tempVarName} is not null ? ({baseEnumType}){tempVarName} : default;");
    }
  }
}
