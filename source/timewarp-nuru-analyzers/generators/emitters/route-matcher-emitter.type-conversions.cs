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
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> customConverters,
    int indent)
  {
    string indentStr = new(' ', indent);

    foreach (ParameterDefinition parameterDefinition in routeDefinition.Parameters)
    {
      if (!parameterDefinition.HasTypeConstraint)
        continue;

      string varName = parameterDefinition.CamelCaseName;
      string escapedVarName = CSharpIdentifierUtils.EscapeIfKeyword(varName);
      string uniqueVarName = $"__{varName}_{routeIndex}";

      string typeConstraint = parameterDefinition.TypeConstraint ?? "";
      string baseType = typeConstraint.EndsWith('?', StringComparison.Ordinal) ? typeConstraint[..^1] : typeConstraint;

      if (UnknownTypeConstraintValidator.IsUnresolved(routeDefinition, parameterDefinition, customConverters))
      {
        EmitUnresolvedParameter(stringBuilder, routeDefinition, parameterDefinition, escapedVarName, uniqueVarName, indentStr);
        continue;
      }

      if (parameterDefinition.IsCatchAll)
      {
        if (baseType.Equals("string", StringComparison.OrdinalIgnoreCase))
          continue;

        EmitCatchAllTypeConversion(stringBuilder, parameterDefinition, escapedVarName, uniqueVarName, baseType, indentStr);
        continue;
      }

      if (TypeConversionMap.IsStringConstraint(baseType))
      {
        string stringType = parameterDefinition.IsOptional ? "string?" : "string";
        stringBuilder.AppendLine($"{indentStr}{stringType} {escapedVarName} = {uniqueVarName};");
        continue;
      }

      (string ClrType, string TryParseCondition)? conversion = TypeConversionMap.GetBuiltInTryConversion(baseType, uniqueVarName, escapedVarName);

      if (conversion is var (clrType, tryParseCondition))
      {
        if (parameterDefinition.IsOptional)
        {
          string tempVarName = $"__{varName}_parsed_{routeIndex}";
          string tryParseWithTemp = TypeConversionMap.GetBuiltInTryConversion(baseType, uniqueVarName, tempVarName)!.Value.TryParseCondition;
          stringBuilder.AppendLine($"{indentStr}{clrType}? {escapedVarName} = null;");
          stringBuilder.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
          stringBuilder.AppendLine($"{indentStr}{{");
          stringBuilder.AppendLine($"{indentStr}  {clrType} {tempVarName};");
          stringBuilder.AppendLine($"{indentStr}  if (!{tryParseWithTemp})");
          stringBuilder.AppendLine($"{indentStr}  {{");
          stringBuilder.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: {baseType}\", \"{parameterDefinition.Name}\");");
          stringBuilder.AppendLine($"{indentStr}    return 1;");
          stringBuilder.AppendLine($"{indentStr}  }}");
          stringBuilder.AppendLine($"{indentStr}  {escapedVarName} = {tempVarName};");
          stringBuilder.AppendLine($"{indentStr}}}");
        }
        else
        {
          stringBuilder.AppendLine($"{indentStr}{clrType} {escapedVarName};");
          stringBuilder.AppendLine($"{indentStr}if (!{tryParseCondition})");
          stringBuilder.AppendLine($"{indentStr}{{");
          stringBuilder.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: {baseType}\", \"{parameterDefinition.Name}\");");
          stringBuilder.AppendLine($"{indentStr}  return 1;");
          stringBuilder.AppendLine($"{indentStr}}}");
        }
      }
      else
      {
        if (baseType.Equals("uri", StringComparison.OrdinalIgnoreCase))
        {
          if (parameterDefinition.IsOptional)
          {
            string tempVarName = $"__{varName}_parsed_{routeIndex}";
            stringBuilder.AppendLine($"{indentStr}global::System.Uri? {escapedVarName} = null;");
            stringBuilder.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  if (!global::System.Uri.TryCreate({uniqueVarName}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? {tempVarName}))");
            stringBuilder.AppendLine($"{indentStr}  {{");
            stringBuilder.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: Uri\", \"{parameterDefinition.Name}\");");
            stringBuilder.AppendLine($"{indentStr}    return 1;");
            stringBuilder.AppendLine($"{indentStr}  }}");
            stringBuilder.AppendLine($"{indentStr}  {escapedVarName} = {tempVarName};");
            stringBuilder.AppendLine($"{indentStr}}}");
          }
          else
          {
            stringBuilder.AppendLine($"{indentStr}if (!global::System.Uri.TryCreate({uniqueVarName}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? {escapedVarName}) || {escapedVarName} is null)");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: Uri\", \"{parameterDefinition.Name}\");");
            stringBuilder.AppendLine($"{indentStr}  return 1;");
            stringBuilder.AppendLine($"{indentStr}}}");
          }

          continue;
        }

        if (baseType.Equals("fileinfo", StringComparison.OrdinalIgnoreCase))
        {
          if (parameterDefinition.IsOptional)
          {
            stringBuilder.AppendLine($"{indentStr}global::System.IO.FileInfo? {escapedVarName} = null;");
            stringBuilder.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  try");
            stringBuilder.AppendLine($"{indentStr}  {{");
            stringBuilder.AppendLine($"{indentStr}    {escapedVarName} = new global::System.IO.FileInfo({uniqueVarName});");
            stringBuilder.AppendLine($"{indentStr}  }}");
            stringBuilder.AppendLine($"{indentStr}  catch (global::System.Exception)");
            stringBuilder.AppendLine($"{indentStr}  {{");
            stringBuilder.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: FileInfo\", \"{parameterDefinition.Name}\");");
            stringBuilder.AppendLine($"{indentStr}    return 1;");
            stringBuilder.AppendLine($"{indentStr}  }}");
            stringBuilder.AppendLine($"{indentStr}}}");
          }
          else
          {
            stringBuilder.AppendLine($"{indentStr}global::System.IO.FileInfo {escapedVarName};");
            stringBuilder.AppendLine($"{indentStr}try");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  {escapedVarName} = new global::System.IO.FileInfo({uniqueVarName});");
            stringBuilder.AppendLine($"{indentStr}}}");
            stringBuilder.AppendLine($"{indentStr}catch (global::System.Exception)");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: FileInfo\", \"{parameterDefinition.Name}\");");
            stringBuilder.AppendLine($"{indentStr}  return 1;");
            stringBuilder.AppendLine($"{indentStr}}}");
          }

          continue;
        }

        if (baseType.Equals("directoryinfo", StringComparison.OrdinalIgnoreCase))
        {
          if (parameterDefinition.IsOptional)
          {
            stringBuilder.AppendLine($"{indentStr}global::System.IO.DirectoryInfo? {escapedVarName} = null;");
            stringBuilder.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  try");
            stringBuilder.AppendLine($"{indentStr}  {{");
            stringBuilder.AppendLine($"{indentStr}    {escapedVarName} = new global::System.IO.DirectoryInfo({uniqueVarName});");
            stringBuilder.AppendLine($"{indentStr}  }}");
            stringBuilder.AppendLine($"{indentStr}  catch (global::System.Exception)");
            stringBuilder.AppendLine($"{indentStr}  {{");
            stringBuilder.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: DirectoryInfo\", \"{parameterDefinition.Name}\");");
            stringBuilder.AppendLine($"{indentStr}    return 1;");
            stringBuilder.AppendLine($"{indentStr}  }}");
            stringBuilder.AppendLine($"{indentStr}}}");
          }
          else
          {
            stringBuilder.AppendLine($"{indentStr}global::System.IO.DirectoryInfo {escapedVarName};");
            stringBuilder.AppendLine($"{indentStr}try");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  {escapedVarName} = new global::System.IO.DirectoryInfo({uniqueVarName});");
            stringBuilder.AppendLine($"{indentStr}}}");
            stringBuilder.AppendLine($"{indentStr}catch (global::System.Exception)");
            stringBuilder.AppendLine($"{indentStr}{{");
            stringBuilder.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. Expected: DirectoryInfo\", \"{parameterDefinition.Name}\");");
            stringBuilder.AppendLine($"{indentStr}  return 1;");
            stringBuilder.AppendLine($"{indentStr}}}");
          }

          continue;
        }

        CustomConverterDefinition? customConverterDefinition = CustomConverterMatcher.Find(baseType, customConverters);

        if (customConverterDefinition is not null)
        {
          EmitCustomTypeConversion(stringBuilder, parameterDefinition, customConverterDefinition, escapedVarName, uniqueVarName, routeIndex, indentStr);
        }
        else
        {
          ParameterBinding? handlerParameterBinding = routeDefinition.HandlerDefinition.ParametersEquatableArray
            .FirstOrDefault(parameterBinding => string.Equals(parameterBinding.SourceName, parameterDefinition.Name, StringComparison.OrdinalIgnoreCase) && parameterBinding.IsEnumType);

          if (handlerParameterBinding is not null)
          {
            EmitEnumTypeConversion(stringBuilder, parameterDefinition, handlerParameterBinding.ParameterTypeName, escapedVarName, uniqueVarName, routeIndex, indentStr);
          }
          else if (parameterDefinition.ResolvedClrTypeName is not null)
          {
            stringBuilder.AppendLine(
              $"{indentStr}// WARNING: No converter found for type constraint '{baseType}'");
            stringBuilder.AppendLine(
              $"{indentStr}// Register a converter with: builder.AddTypeConverter<YourConverter>();");
          }
        }
      }
    }
  }

  private static void EmitCatchAllTypeConversion(
    StringBuilder stringBuilder,
    ParameterDefinition parameterDefinition,
    string varName,
    string uniqueVarName,
    string baseType,
    string indentStr)
  {
    string errorStatement =
      $"app.WriteArgumentError($\"Error: Invalid value in '{parameterDefinition.Name}'. Expected: {baseType}[]\", \"{parameterDefinition.Name}\");";
    bool converted = EmitBuiltInArrayConversion(
      stringBuilder,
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
      stringBuilder.AppendLine($"{indentStr}string[] {varName} = {uniqueVarName};");
    }
  }

  private static void EmitCustomTypeConversion(
    StringBuilder stringBuilder,
    ParameterDefinition parameterDefinition,
    CustomConverterDefinition customConverterDefinition,
    string escapedVarName,
    string uniqueVarName,
    int routeIndex,
    string indentStr)
  {
    string converterVarName = $"__converter_{parameterDefinition.CamelCaseName}_{routeIndex}";
    string tempVarName = $"__temp_{parameterDefinition.CamelCaseName}_{routeIndex}";

    string targetType = !string.IsNullOrEmpty(customConverterDefinition.TargetTypeName)
      ? customConverterDefinition.TargetTypeName
      : $"global::{GetTargetTypeFromConverterName(customConverterDefinition.ConverterTypeName)}";

    if (parameterDefinition.IsOptional)
    {
      stringBuilder.AppendLine($"{indentStr}{targetType}? {escapedVarName} = null;");
      stringBuilder.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
      stringBuilder.AppendLine($"{indentStr}{{");
      stringBuilder.AppendLine($"{indentStr}  var {converterVarName} = new {customConverterDefinition.ConverterTypeName}();");
      stringBuilder.AppendLine($"{indentStr}  if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine($"{indentStr}  {{");
      stringBuilder.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid {GetSimpleTypeName(targetType)} value for parameter '{parameterDefinition.Name}': '{{{uniqueVarName}}}'\", \"{parameterDefinition.Name}\");");
      stringBuilder.AppendLine($"{indentStr}    return 1;");
      stringBuilder.AppendLine($"{indentStr}  }}");
      stringBuilder.AppendLine($"{indentStr}  {escapedVarName} = ({targetType}){tempVarName}!;");
      stringBuilder.AppendLine($"{indentStr}}}");
    }
    else
    {
      stringBuilder.AppendLine($"{indentStr}var {converterVarName} = new {customConverterDefinition.ConverterTypeName}();");
      stringBuilder.AppendLine($"{indentStr}if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine($"{indentStr}{{");
      stringBuilder.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid {GetSimpleTypeName(targetType)} value for parameter '{parameterDefinition.Name}': '{{{uniqueVarName}}}'\", \"{parameterDefinition.Name}\");");
      stringBuilder.AppendLine($"{indentStr}  return 1;");
      stringBuilder.AppendLine($"{indentStr}}}");
      stringBuilder.AppendLine($"{indentStr}{targetType} {escapedVarName} = ({targetType}){tempVarName}!;");
    }
  }

  private static void EmitEnumTypeConversion(
    StringBuilder stringBuilder,
    ParameterDefinition parameterDefinition,
    string enumTypeName,
    string escapedVarName,
    string uniqueVarName,
    int routeIndex,
    string indentStr)
  {
    string converterVarName = $"__enumConverter_{parameterDefinition.CamelCaseName}_{routeIndex}";
    string tempVarName = $"__temp_{parameterDefinition.CamelCaseName}_{routeIndex}";

    if (enumTypeName.EndsWith('?', StringComparison.Ordinal))
      enumTypeName = enumTypeName[..^1];

    if (parameterDefinition.IsOptional)
    {
      stringBuilder.AppendLine($"{indentStr}{enumTypeName}? {escapedVarName} = null;");
      stringBuilder.AppendLine($"{indentStr}if ({uniqueVarName} is not null)");
      stringBuilder.AppendLine($"{indentStr}{{");
      stringBuilder.AppendLine($"{indentStr}  var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{enumTypeName}>();");
      stringBuilder.AppendLine($"{indentStr}  if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine($"{indentStr}  {{");
      stringBuilder.AppendLine($"{indentStr}    app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{parameterDefinition.Name}\");");
      stringBuilder.AppendLine($"{indentStr}    return 1;");
      stringBuilder.AppendLine($"{indentStr}  }}");
      stringBuilder.AppendLine($"{indentStr}  {escapedVarName} = ({enumTypeName}){tempVarName}!;");
      stringBuilder.AppendLine($"{indentStr}}}");
    }
    else
    {
      stringBuilder.AppendLine($"{indentStr}var {converterVarName} = new global::TimeWarp.Nuru.EnumTypeConverter<{enumTypeName}>();");
      stringBuilder.AppendLine($"{indentStr}if (!{converterVarName}.TryConvert({uniqueVarName}, out object? {tempVarName}))");
      stringBuilder.AppendLine($"{indentStr}{{");
      stringBuilder.AppendLine($"{indentStr}  app.WriteArgumentError($\"Error: Invalid value '{{{uniqueVarName}}}' for parameter '{parameterDefinition.Name}'. {{{converterVarName}.GetValidValuesMessage()}}\", \"{parameterDefinition.Name}\");");
      stringBuilder.AppendLine($"{indentStr}  return 1;");
      stringBuilder.AppendLine($"{indentStr}}}");
      stringBuilder.AppendLine($"{indentStr}{enumTypeName} {escapedVarName} = ({enumTypeName}){tempVarName}!;");
    }
  }
}
