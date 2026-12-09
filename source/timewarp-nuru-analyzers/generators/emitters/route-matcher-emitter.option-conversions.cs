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
    StringBuilder sb,
    OptionDefinition option,
    string varName,
    string rawVarName,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    RouteDefinition route)
  {
    if (UnknownTypeConstraintValidator.IsUnresolved(route, option, customConverters))
    {
      EmitUnresolvedOption(sb, route, option, varName, "string?", rawVarName);
      return;
    }

    string typeConstraint = option.TypeConstraint ?? "";
    string baseType = typeConstraint.EndsWith('?', StringComparison.Ordinal) ? typeConstraint[..^1] : typeConstraint;
    string optionDisplay = option.LongForm is not null ? $"--{option.LongForm}" : $"-{option.ShortForm}";
    string compoundName = CSharpIdentifierUtils.Bare(varName);

    bool isNullableValueType = typeConstraint.EndsWith('?', StringComparison.Ordinal);
    (string ClrType, string TryParseCondition)? conversion = TypeConversionMap.GetBuiltInTryConversion(baseType, rawVarName, varName);

    if (conversion is var (clrType, tryParseCondition))
    {
      if (isNullableValueType)
      {
        string tempVarName = $"__{compoundName}_parsed_{routeIndex}";
        sb.AppendLine($"      {clrType}? {varName} = null;");
        sb.AppendLine($"      if ({rawVarName} is not null)");
        sb.AppendLine("      {");
        sb.AppendLine($"        if ({tryParseCondition.Replace($"out {varName}", $"out {clrType} {tempVarName}", StringComparison.Ordinal)})");
        sb.AppendLine("        {");
        sb.AppendLine($"          {varName} = {tempVarName};");
        sb.AppendLine("        }");
        sb.AppendLine("        else");
        sb.AppendLine("        {");
        sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");");
        sb.AppendLine("          return 1;");
        sb.AppendLine("        }");
        sb.AppendLine("      }");
      }
      else
      {
        string defaultValue = option.DefaultValueLiteral ?? "default";

        if (option.ParameterIsOptional || option.DefaultValueLiteral is not null)
        {
          sb.AppendLine($"      {clrType} {varName} = {defaultValue};");
          sb.AppendLine($"      if ({rawVarName} is not null && !{tryParseCondition})");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
        }
        else
        {
          sb.AppendLine($"      {clrType} {varName} = default;");
          sb.AppendLine($"      if ({rawVarName} is not null && !{tryParseCondition})");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: {baseType}\", \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
        }
      }
    }
    else
    {
      if (baseType.Equals("uri", StringComparison.OrdinalIgnoreCase))
      {
        if (option.ParameterIsOptional)
        {
          string tempVarName = $"__{compoundName}_parsed_{routeIndex}";
          sb.AppendLine($"      global::System.Uri? {varName} = null;");
          sb.AppendLine($"      if ({rawVarName} is not null)");
          sb.AppendLine("      {");
          sb.AppendLine($"        if (!global::System.Uri.TryCreate({rawVarName}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? {tempVarName}))");
          sb.AppendLine("        {");
          sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: Uri\", \"{optionDisplay}\");");
          sb.AppendLine("          return 1;");
          sb.AppendLine("        }");
          sb.AppendLine($"        {varName} = {tempVarName};");
          sb.AppendLine("      }");
        }
        else
        {
          sb.AppendLine($"      global::System.Uri? {varName} = null;");
          sb.AppendLine($"      if ({rawVarName} is not null && !global::System.Uri.TryCreate({rawVarName}, global::System.UriKind.RelativeOrAbsolute, out {varName}))");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: Uri\", \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
        }

        return;
      }

      if (baseType.Equals("fileinfo", StringComparison.OrdinalIgnoreCase))
      {
        if (option.ParameterIsOptional)
        {
          sb.AppendLine($"      global::System.IO.FileInfo? {varName} = null;");
          sb.AppendLine($"      if ({rawVarName} is not null)");
          sb.AppendLine("      {");
          sb.AppendLine("        try");
          sb.AppendLine("        {");
          sb.AppendLine($"          {varName} = new global::System.IO.FileInfo({rawVarName});");
          sb.AppendLine("        }");
          sb.AppendLine("        catch (global::System.Exception)");
          sb.AppendLine("        {");
          sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: FileInfo\", \"{optionDisplay}\");");
          sb.AppendLine("          return 1;");
          sb.AppendLine("        }");
          sb.AppendLine("      }");
        }
        else
        {
          sb.AppendLine($"      global::System.IO.FileInfo? {varName} = null;");
          sb.AppendLine($"      if ({rawVarName} is null)");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Missing value for option '{optionDisplay}'. Expected: FileInfo\", global::TimeWarp.Nuru.NuruBindErrorKind.MissingValue, \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
          sb.AppendLine("      try");
          sb.AppendLine("      {");
          sb.AppendLine($"        {varName} = new global::System.IO.FileInfo({rawVarName});");
          sb.AppendLine("      }");
          sb.AppendLine("      catch (global::System.Exception)");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: FileInfo\", \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
        }

        return;
      }

      if (baseType.Equals("directoryinfo", StringComparison.OrdinalIgnoreCase))
      {
        if (option.ParameterIsOptional)
        {
          sb.AppendLine($"      global::System.IO.DirectoryInfo? {varName} = null;");
          sb.AppendLine($"      if ({rawVarName} is not null)");
          sb.AppendLine("      {");
          sb.AppendLine("        try");
          sb.AppendLine("        {");
          sb.AppendLine($"          {varName} = new global::System.IO.DirectoryInfo({rawVarName});");
          sb.AppendLine("        }");
          sb.AppendLine("        catch (global::System.Exception)");
          sb.AppendLine("        {");
          sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: DirectoryInfo\", \"{optionDisplay}\");");
          sb.AppendLine("          return 1;");
          sb.AppendLine("        }");
          sb.AppendLine("      }");
        }
        else
        {
          sb.AppendLine($"      global::System.IO.DirectoryInfo? {varName} = null;");
          sb.AppendLine($"      if ({rawVarName} is null)");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Missing value for option '{optionDisplay}'. Expected: DirectoryInfo\", global::TimeWarp.Nuru.NuruBindErrorKind.MissingValue, \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
          sb.AppendLine("      try");
          sb.AppendLine("      {");
          sb.AppendLine($"        {varName} = new global::System.IO.DirectoryInfo({rawVarName});");
          sb.AppendLine("      }");
          sb.AppendLine("      catch (global::System.Exception)");
          sb.AppendLine("      {");
          sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. Expected: DirectoryInfo\", \"{optionDisplay}\");");
          sb.AppendLine("        return 1;");
          sb.AppendLine("      }");
        }

        return;
      }

      CustomConverterDefinition? converter = CustomConverterMatcher.Find(baseType, customConverters);

      if (converter is not null)
      {
        EmitOptionCustomTypeConversion(sb, option, converter, varName, rawVarName, routeIndex);
      }
      else
      {
        string optionName = option.LongForm ?? option.ShortForm!;
        ParameterBinding? handlerParam = route.Handler.Parameters
          .FirstOrDefault(p =>
            string.Equals(p.SourceName, optionName, StringComparison.OrdinalIgnoreCase) &&
            p.IsEnumType);

        if (handlerParam is not null)
        {
          EmitOptionEnumTypeConversion(sb, option, handlerParam.ParameterTypeName, varName, rawVarName, routeIndex);
        }
        else
        {
          sb.AppendLine(
            $"      string? {varName} = {rawVarName};");
        }
      }
    }
  }

  private static void EmitOptionCustomTypeConversion(
    StringBuilder sb,
    OptionDefinition option,
    CustomConverterDefinition converter,
    string varName,
    string rawVarName,
    int routeIndex)
  {
    string compoundName = CSharpIdentifierUtils.Bare(varName);
    string converterVarName = $"__converter_{compoundName}_{routeIndex}";
    string tempVarName = $"__temp_{compoundName}_{routeIndex}";

    string targetType = !string.IsNullOrEmpty(converter.TargetTypeName)
      ? converter.TargetTypeName
      : $"global::{GetTargetTypeFromConverterName(converter.ConverterTypeName)}";

    if (option.ParameterIsOptional)
    {
      sb.AppendLine($"      {targetType}? {varName} = null;");
      sb.AppendLine($"      if ({rawVarName} is not null)");
      sb.AppendLine("      {");
      sb.AppendLine($"        var {converterVarName} = new {converter.ConverterTypeName}();");
      sb.AppendLine($"        if (!{converterVarName}.TryConvert({rawVarName}, out object? {tempVarName}))");
      sb.AppendLine("        {");
      sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid {targetType} value for option '{option.LongForm ?? option.ShortForm}': '{{{rawVarName}}}'\", \"{option.LongForm ?? option.ShortForm}\");");
      sb.AppendLine("          return 1;");
      sb.AppendLine("        }");
      sb.AppendLine($"        {varName} = ({targetType}){tempVarName}!;");
      sb.AppendLine("      }");
    }
    else
    {
      sb.AppendLine($"      var {converterVarName} = new {converter.ConverterTypeName}();");
      sb.AppendLine($"      object? {tempVarName} = null;");
      sb.AppendLine($"      if ({rawVarName} is not null && !{converterVarName}.TryConvert({rawVarName}, out {tempVarName}))");
      sb.AppendLine("      {");
      sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid {targetType} value for option '{option.LongForm ?? option.ShortForm}': '{{{rawVarName}}}'\", \"{option.LongForm ?? option.ShortForm}\");");
      sb.AppendLine("        return 1;");
      sb.AppendLine("      }");
      sb.AppendLine($"      {targetType} {varName} = {tempVarName} is not null ? ({targetType}){tempVarName} : default;");
    }
  }

  private static void EmitOptionEnumTypeConversion(
    StringBuilder sb,
    OptionDefinition option,
    string enumTypeName,
    string varName,
    string rawVarName,
    int routeIndex)
  {
    string compoundName = CSharpIdentifierUtils.Bare(varName);
    string converterVarName = $"__enumConverter_{compoundName}_{routeIndex}";
    string tempVarName = $"__temp_{compoundName}_{routeIndex}";
    string optionDisplay = option.LongForm is not null ? $"--{option.LongForm}" : $"-{option.ShortForm}";

    string baseEnumType = enumTypeName.EndsWith('?', StringComparison.Ordinal) ? enumTypeName[..^1] : enumTypeName;

    if (option.ParameterIsOptional)
    {
      sb.AppendLine($"      {baseEnumType}? {varName} = {option.DefaultValueLiteral ?? "null"};");
      sb.AppendLine($"      if ({rawVarName} is not null)");
      sb.AppendLine("      {");
      sb.AppendLine($"        var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
      sb.AppendLine($"        if (!{converterVarName}.TryConvert({rawVarName}, out object? {tempVarName}))");
      sb.AppendLine("        {");
      sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
      sb.AppendLine("          return 1;");
      sb.AppendLine("        }");
      sb.AppendLine($"        {varName} = ({baseEnumType}){tempVarName}!;");
      sb.AppendLine("      }");
    }
    else if (option.DefaultValueLiteral is not null)
    {
      sb.AppendLine($"      {baseEnumType} {varName} = {option.DefaultValueLiteral};");
      sb.AppendLine($"      if ({rawVarName} is not null)");
      sb.AppendLine("      {");
      sb.AppendLine($"        var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
      sb.AppendLine($"        if (!{converterVarName}.TryConvert({rawVarName}, out object? {tempVarName}))");
      sb.AppendLine("        {");
      sb.AppendLine($"          app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
      sb.AppendLine("          return 1;");
      sb.AppendLine("        }");
      sb.AppendLine($"        {varName} = ({baseEnumType}){tempVarName}!;");
      sb.AppendLine("      }");
    }
    else
    {
      sb.AppendLine($"      var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{baseEnumType}>();");
      sb.AppendLine($"      object? {tempVarName} = null;");
      sb.AppendLine($"      if ({rawVarName} is not null && !{converterVarName}.TryConvert({rawVarName}, out {tempVarName}))");
      sb.AppendLine("      {");
      sb.AppendLine($"        app.WriteArgumentError($\"Error: Invalid value '{{{rawVarName}}}' for option '{optionDisplay}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{optionDisplay}\");");
      sb.AppendLine("        return 1;");
      sb.AppendLine("      }");
      sb.AppendLine($"      {baseEnumType} {varName} = {tempVarName} is not null ? ({baseEnumType}){tempVarName} : default;");
    }
  }
}
