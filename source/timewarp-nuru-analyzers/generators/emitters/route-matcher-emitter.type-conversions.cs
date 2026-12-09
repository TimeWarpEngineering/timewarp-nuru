#region Purpose
// Emits parameter type conversions for routes.
#endregion

#region Design
// - A failed TryParse skips the route rather than erroring; typed parameters are captured under route-unique
//   names and re-declared with the original name.
// - A constraint with no conversion is reported by NURU_S010; the value is still declared so the output
//   compiles.
// - A `string` constraint binds the captured value untyped (string? when the parameter is optional); a
//   catch-all stays `string[]`.
// - A custom converter is matched by target type name, simple target type name, constraint alias, then the
//   converter name minus its `Converter` suffix.
// - With no converter found the emitter writes a warning comment into the generated code instead of failing.
// - A nullable enum parameter arrives as `Env?`; the converter needs the bare enum.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitTypeConversions(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    int indent)
  {
    string indentStr = new(' ', indent);

    foreach (ParameterDefinition param in route.Parameters)
    {
      if (!param.HasTypeConstraint)
        continue;

      string varName = param.CamelCaseName;
      string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
      string uniqueVarName = $"__{varName}_{routeIndex}";

      string typeConstraint = param.TypeConstraint ?? "";
      string baseType = typeConstraint.EndsWith('?', StringComparison.Ordinal) ? typeConstraint[..^1] : typeConstraint;

      if (UnknownTypeConstraintValidator.IsUnresolved(route, param, customConverters))
      {
        EmitUnresolvedParameter(sb, route, param, escapedVarName, uniqueVarName, indentStr);
        continue;
      }

      if (param.IsCatchAll)
      {
        if (baseType.Equals("string", StringComparison.OrdinalIgnoreCase))
          continue;

        EmitCatchAllTypeConversion(sb, param, escapedVarName, uniqueVarName, baseType, indentStr);
        continue;
      }

      if (TypeConversionMap.IsStringConstraint(baseType))
      {
        string stringType = param.IsOptional ? "string?" : "string";
        sb.AppendLine($"{indentStr}{stringType} {escapedVarName} = {uniqueVarName};");
        continue;
      }

      (string ClrType, string TryParseCondition)? conversion = TypeConversionMap.GetBuiltInTryConversion(baseType, uniqueVarName, escapedVarName);

      if (conversion is var (clrType, tryParseCondition))
      {
        if (param.IsOptional)
        {
          string tempVarName = $"__{varName}_parsed_{routeIndex}";
          string tryParseWithTemp = TypeConversionMap.GetBuiltInTryConversion(baseType, uniqueVarName, tempVarName)!.Value.TryParseCondition;
          sb.AppendLine($"{indentStr}{clrType}? {escapedVarName} = null;");
          sb.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
          sb.AppendLine($"{indentStr}{{");
          sb.AppendLine($"{indentStr}  {clrType} {tempVarName};");
          sb.AppendLine($"{indentStr}  if (!{tryParseWithTemp})");
          sb.AppendLine($"{indentStr}  {{");
          sb.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: {baseType}\", \"{param.Name}\");");
          sb.AppendLine($"{indentStr}    return 1;");
          sb.AppendLine($"{indentStr}  }}");
          sb.AppendLine($"{indentStr}  {escapedVarName} = {tempVarName};");
          sb.AppendLine($"{indentStr}}}");
        }
        else
        {
          sb.AppendLine($"{indentStr}{clrType} {escapedVarName};");
          sb.AppendLine($"{indentStr}if (!{tryParseCondition})");
          sb.AppendLine($"{indentStr}{{");
          sb.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: {baseType}\", \"{param.Name}\");");
          sb.AppendLine($"{indentStr}  return 1;");
          sb.AppendLine($"{indentStr}}}");
        }
      }
      else
      {
        if (baseType.Equals("uri", StringComparison.OrdinalIgnoreCase))
        {
          if (param.IsOptional)
          {
            string tempVarName = $"__{varName}_parsed_{routeIndex}";
            sb.AppendLine($"{indentStr}global::System.Uri? {escapedVarName} = null;");
            sb.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  if (!global::System.Uri.TryCreate({uniqueVarName}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? {tempVarName}))");
            sb.AppendLine($"{indentStr}  {{");
            sb.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: Uri\", \"{param.Name}\");");
            sb.AppendLine($"{indentStr}    return 1;");
            sb.AppendLine($"{indentStr}  }}");
            sb.AppendLine($"{indentStr}  {escapedVarName} = {tempVarName};");
            sb.AppendLine($"{indentStr}}}");
          }
          else
          {
            sb.AppendLine($"{indentStr}if (!global::System.Uri.TryCreate({uniqueVarName}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? {escapedVarName}) || {escapedVarName} is null)");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: Uri\", \"{param.Name}\");");
            sb.AppendLine($"{indentStr}  return 1;");
            sb.AppendLine($"{indentStr}}}");
          }

          continue;
        }

        if (baseType.Equals("fileinfo", StringComparison.OrdinalIgnoreCase))
        {
          if (param.IsOptional)
          {
            sb.AppendLine($"{indentStr}global::System.IO.FileInfo? {escapedVarName} = null;");
            sb.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  try");
            sb.AppendLine($"{indentStr}  {{");
            sb.AppendLine($"{indentStr}    {escapedVarName} = new global::System.IO.FileInfo({uniqueVarName});");
            sb.AppendLine($"{indentStr}  }}");
            sb.AppendLine($"{indentStr}  catch (global::System.Exception)");
            sb.AppendLine($"{indentStr}  {{");
            sb.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: FileInfo\", \"{param.Name}\");");
            sb.AppendLine($"{indentStr}    return 1;");
            sb.AppendLine($"{indentStr}  }}");
            sb.AppendLine($"{indentStr}}}");
          }
          else
          {
            sb.AppendLine($"{indentStr}global::System.IO.FileInfo {escapedVarName};");
            sb.AppendLine($"{indentStr}try");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  {escapedVarName} = new global::System.IO.FileInfo({uniqueVarName});");
            sb.AppendLine($"{indentStr}}}");
            sb.AppendLine($"{indentStr}catch (global::System.Exception)");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: FileInfo\", \"{param.Name}\");");
            sb.AppendLine($"{indentStr}  return 1;");
            sb.AppendLine($"{indentStr}}}");
          }

          continue;
        }

        if (baseType.Equals("directoryinfo", StringComparison.OrdinalIgnoreCase))
        {
          if (param.IsOptional)
          {
            sb.AppendLine($"{indentStr}global::System.IO.DirectoryInfo? {escapedVarName} = null;");
            sb.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  try");
            sb.AppendLine($"{indentStr}  {{");
            sb.AppendLine($"{indentStr}    {escapedVarName} = new global::System.IO.DirectoryInfo({uniqueVarName});");
            sb.AppendLine($"{indentStr}  }}");
            sb.AppendLine($"{indentStr}  catch (global::System.Exception)");
            sb.AppendLine($"{indentStr}  {{");
            sb.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: DirectoryInfo\", \"{param.Name}\");");
            sb.AppendLine($"{indentStr}    return 1;");
            sb.AppendLine($"{indentStr}  }}");
            sb.AppendLine($"{indentStr}}}");
          }
          else
          {
            sb.AppendLine($"{indentStr}global::System.IO.DirectoryInfo {escapedVarName};");
            sb.AppendLine($"{indentStr}try");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  {escapedVarName} = new global::System.IO.DirectoryInfo({uniqueVarName});");
            sb.AppendLine($"{indentStr}}}");
            sb.AppendLine($"{indentStr}catch (global::System.Exception)");
            sb.AppendLine($"{indentStr}{{");
            sb.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. Expected: DirectoryInfo\", \"{param.Name}\");");
            sb.AppendLine($"{indentStr}  return 1;");
            sb.AppendLine($"{indentStr}}}");
          }

          continue;
        }

        CustomConverterDefinition? converter = CustomConverterMatcher.Find(baseType, customConverters);

        if (converter is not null)
        {
          EmitCustomTypeConversion(sb, param, converter, escapedVarName, uniqueVarName, routeIndex, indentStr);
        }
        else
        {
          ParameterBinding? handlerParam = route.Handler.Parameters
            .FirstOrDefault(p => string.Equals(p.SourceName, param.Name, StringComparison.OrdinalIgnoreCase) && p.IsEnumType);

          if (handlerParam is not null)
          {
            EmitEnumTypeConversion(sb, param, handlerParam.ParameterTypeName, escapedVarName, uniqueVarName, routeIndex, indentStr);
          }
          else if (param.ResolvedClrTypeName is not null)
          {
            sb.AppendLine(
              $"{indentStr}// WARNING: No converter found for type constraint '{baseType}'");
            sb.AppendLine(
              $"{indentStr}// Register a converter with: builder.AddTypeConverter<YourConverter>();");
          }
        }
      }
    }
  }

  private static void EmitCatchAllTypeConversion(
    StringBuilder sb,
    ParameterDefinition param,
    string varName,
    string uniqueVarName,
    string baseType,
    string indentStr)
  {
    string errorStatement =
      $"app.WriteArgumentError($\"Error: Invalid value in '{param.Name}'. Expected: {baseType}[]\", \"{param.Name}\");";
    bool converted = EmitBuiltInArrayConversion(
      sb,
      indentStr,
      baseType,
      varName,
      uniqueVarName,
      $"{uniqueVarName}.Length",
      $"{uniqueVarName}_i",
      $"{uniqueVarName}_s",
      $"{uniqueVarName}_parsed",
      errorStatement);
    if (!converted)
    {
      sb.AppendLine($"{indentStr}string[] {varName} = {uniqueVarName};");
    }
  }

  private static void EmitCustomTypeConversion(
    StringBuilder sb,
    ParameterDefinition param,
    CustomConverterDefinition converter,
    string escapedVarName,
    string uniqueVarName,
    int routeIndex,
    string indentStr)
  {
    string converterVarName = $"__converter_{param.CamelCaseName}_{routeIndex}";
    string tempVarName = $"__temp_{param.CamelCaseName}_{routeIndex}";

    string targetType = !string.IsNullOrEmpty(converter.TargetTypeName)
      ? converter.TargetTypeName
      : $"global::{GetTargetTypeFromConverterName(converter.ConverterTypeName)}";

    if (param.IsOptional)
    {
      sb.AppendLine($"{indentStr}{targetType}? {escapedVarName} = null;");
      sb.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
      sb.AppendLine($"{indentStr}{{");
      sb.AppendLine($"{indentStr}  var {converterVarName} = new {converter.ConverterTypeName}();");
      sb.AppendLine($"{indentStr}  if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      sb.AppendLine($"{indentStr}  {{");
      sb.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid {GetSimpleTypeName(targetType)} value for parameter '{param.Name}': '{{{uniqueVarName}}}'\", \"{param.Name}\");");
      sb.AppendLine($"{indentStr}    return 1;");
      sb.AppendLine($"{indentStr}  }}");
      sb.AppendLine($"{indentStr}  {escapedVarName} = ({targetType}){tempVarName}!;");
      sb.AppendLine($"{indentStr}}}");
    }
    else
    {
      sb.AppendLine($"{indentStr}var {converterVarName} = new {converter.ConverterTypeName}();");
      sb.AppendLine($"{indentStr}if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      sb.AppendLine($"{indentStr}{{");
      sb.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid {GetSimpleTypeName(targetType)} value for parameter '{param.Name}': '{{{uniqueVarName}}}'\", \"{param.Name}\");");
      sb.AppendLine($"{indentStr}  return 1;");
      sb.AppendLine($"{indentStr}}}");
      sb.AppendLine($"{indentStr}{targetType} {escapedVarName} = ({targetType}){tempVarName}!;");
    }
  }

  private static void EmitEnumTypeConversion(
    StringBuilder sb,
    ParameterDefinition param,
    string enumTypeName,
    string escapedVarName,
    string uniqueVarName,
    int routeIndex,
    string indentStr)
  {
    string converterVarName = $"__enumConverter_{param.CamelCaseName}_{routeIndex}";
    string tempVarName = $"__temp_{param.CamelCaseName}_{routeIndex}";

    if (enumTypeName.EndsWith('?', StringComparison.Ordinal))
      enumTypeName = enumTypeName[..^1];

    if (param.IsOptional)
    {
      sb.AppendLine($"{indentStr}{enumTypeName}? {escapedVarName} = null;");
      sb.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
      sb.AppendLine($"{indentStr}{{");
      sb.AppendLine($"{indentStr}  var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{enumTypeName}>();");
      sb.AppendLine($"{indentStr}  if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      sb.AppendLine($"{indentStr}  {{");
      sb.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{param.Name}\");");
      sb.AppendLine($"{indentStr}    return 1;");
      sb.AppendLine($"{indentStr}  }}");
      sb.AppendLine($"{indentStr}  {escapedVarName} = ({enumTypeName}){tempVarName}!;");
      sb.AppendLine($"{indentStr}}}");
    }
    else
    {
      sb.AppendLine($"{indentStr}var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{enumTypeName}>();");
      sb.AppendLine($"{indentStr}if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      sb.AppendLine($"{indentStr}{{");
      sb.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{param.Name}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{param.Name}\");");
      sb.AppendLine($"{indentStr}  return 1;");
      sb.AppendLine($"{indentStr}}}");
      sb.AppendLine($"{indentStr}{enumTypeName} {escapedVarName} = ({enumTypeName}){tempVarName}!;");
    }
  }
}
