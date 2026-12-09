#region Purpose
// Emits JSON value assignment and conversion code.
#endregion

#region Design
// - A value that fails inside a member (unknown enum name, nested type mismatch, unparsable ID) is a bind
//   error for that member, never a crash or handler fault.
// - An unconvertible type constraint is reported by NURU_S010; the emitter assigns default so that is the
//   only error.
// - Built-in element types, including Uri, FileInfo and DirectoryInfo, are converted by the same element
//   path.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{

  private static void EmitAssignFromJson(StringBuilder stringBuilder, Slot slot, string element, Fail fail, string patternLiteral, int indent)
  {
    string ind = new(' ', indent);
    if (slot.IsNullable)
    {
      stringBuilder.AppendLine($"{ind}if ({element}.ValueKind == global::System.Text.Json.JsonValueKind.Null)");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  {slot.VariableName} = null;");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      EmitAssignFromJsonCore(stringBuilder, slot, element, fail, patternLiteral, indent + 2);
      stringBuilder.AppendLine($"{ind}}}");
    }
    else
    {
      EmitAssignFromJsonCore(stringBuilder, slot, element, fail, patternLiteral, indent);
    }
  }

  private static void EmitAssignFromJsonCore(StringBuilder stringBuilder, Slot slot, string element, Fail fail, string patternLiteral, int indent)
  {
    string ind = new(' ', indent);
    switch (slot.ValueShape)
    {
      case ValueShape.Bool:
        stringBuilder.AppendLine($"{ind}{slot.VariableName} = {element}.GetBoolean();");
        break;

      case ValueShape.Number:
        string clr = slot.NumberClr ?? "int";
        string call = TryGetCall(slot, element, $"{clr} __num_{slot.Id}") ?? "false";
        stringBuilder.AppendLine($"{ind}if (!{call})");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}}}");
        stringBuilder.AppendLine($"{ind}else");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  {slot.VariableName} = __num_{slot.Id};");
        stringBuilder.AppendLine($"{ind}}}");
        break;

      case ValueShape.Text:
      case ValueShape.Enum:
        stringBuilder.AppendLine($"{ind}string? __raw_{slot.Id} = {element}.GetString();");
        EmitAssignScalarFromString(stringBuilder, slot, $"__raw_{slot.Id}", fail, indent);
        break;

      case ValueShape.TextList:
      case ValueShape.NumberList:
      case ValueShape.EnumList:
        stringBuilder.AppendLine($"{ind}global::System.Collections.Generic.List<string> __items_{slot.Id} = new();");
        stringBuilder.AppendLine($"{ind}foreach (global::System.Text.Json.JsonElement __item in {element}.EnumerateArray())");
        stringBuilder.AppendLine($"{ind}{{");
        if (slot.ValueShape == ValueShape.NumberList)
        {
          string itemClr = slot.NumberClr ?? "int";
          stringBuilder.AppendLine($"{ind}  {itemClr} __itemNum;");
          string itemCall = TryGetCall(slot, "__item", "__itemNum") ?? "false";
          stringBuilder.AppendLine($"{ind}  if (!{itemCall})");
          stringBuilder.AppendLine($"{ind}  {{");
          stringBuilder.AppendLine($"{ind}    __ok = false;");
          stringBuilder.AppendLine($"{ind}    {fail.Assign()}");
          stringBuilder.AppendLine($"{ind}    break;");
          stringBuilder.AppendLine($"{ind}  }}");
          stringBuilder.AppendLine($"{ind}  __items_{slot.Id}.Add(__itemNum.ToString(global::System.Globalization.CultureInfo.InvariantCulture));");
        }
        else
        {
          if (IsBoolName(slot.BaseConstraint))
          {
            stringBuilder.AppendLine($"{ind}  __items_{slot.Id}.Add(__item.ValueKind == global::System.Text.Json.JsonValueKind.True ? \"true\" : \"false\");");
          }
          else
          {
            stringBuilder.AppendLine($"{ind}  __items_{slot.Id}.Add(__item.GetString() ?? \"\");");
          }
        }

        stringBuilder.AppendLine($"{ind}}}");
        stringBuilder.AppendLine($"{ind}if (__ok)");
        stringBuilder.AppendLine($"{ind}{{");
        EmitAssignListFromStrings(stringBuilder, slot, $"__items_{slot.Id}", fail, indent + 2);
        stringBuilder.AppendLine($"{ind}}}");
        break;

      case ValueShape.Json:
        string jsonType = slot.DeclaredType ?? "object";
        stringBuilder.AppendLine($"{ind}try");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  {slot.VariableName} = ({jsonType})global::System.Text.Json.JsonSerializer.Deserialize({element}, typeof({jsonType}), global::TimeWarp.Nuru.Generated.NuruJsonMemberContext.Default)!;");
        stringBuilder.AppendLine($"{ind}}}");
        stringBuilder.AppendLine($"{ind}catch (global::System.Exception __jx_{slot.Id}) when (global::TimeWarp.Nuru.NuruBindError.IsJsonMemberFailure(__jx_{slot.Id}))");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  __fail ??= global::TimeWarp.Nuru.NuruBindError.ForJsonMember({fail.KeyExpression}, \"{patternLiteral}\", __jx_{slot.Id});");
        stringBuilder.AppendLine($"{ind}}}");
        break;
    }
  }

  private static void EmitAssignScalarFromString(StringBuilder stringBuilder, Slot slot, string raw, Fail fail, int indent)
  {
    string ind = new(' ', indent);
    if (slot.Unresolved)
    {
      EmitAssignUnresolved(stringBuilder, slot, ind);
      return;
    }

    if (slot.ValueShape == ValueShape.Enum && slot.EnumTypeName is not null)
    {
      stringBuilder.AppendLine($"{ind}global::TimeWarp.Nuru.EnumTypeConverter<{slot.EnumTypeName}> __enum_{slot.Id} = new();");
      stringBuilder.AppendLine($"{ind}if (!__enum_{slot.Id}.TryConvert({raw}, out object? __enumObj_{slot.Id}))");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __ok = false;");
      string validValues = $"\" \" + __enum_{slot.Id}.GetValidValuesMessage()";
      stringBuilder.AppendLine($"{ind}  {fail.Assign(validValues)}");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  {slot.VariableName} = ({slot.EnumTypeName})__enumObj_{slot.Id}!;");
      stringBuilder.AppendLine($"{ind}}}");
      return;
    }

    if (slot.CustomConverterDefinition is not null)
    {
      stringBuilder.AppendLine($"{ind}{slot.CustomConverterDefinition.ConverterTypeName} __conv_{slot.Id} = new();");
      stringBuilder.AppendLine($"{ind}if ({raw} is null || !__conv_{slot.Id}.TryConvert({raw}, out object? __convObj_{slot.Id}))");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __ok = false;");
      stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  {slot.VariableName} = ({slot.DeclaredType ?? slot.CustomConverterDefinition.TargetTypeName})__convObj_{slot.Id}!;");
      stringBuilder.AppendLine($"{ind}}}");
      return;
    }

    if (slot.BaseConstraint is not null && IsSpecialParse(slot.BaseConstraint))
    {
      EmitSpecialParse(stringBuilder, slot, raw, fail, indent);
      return;
    }

    (string ClrType, string TryParseCondition)? builtin = slot.BaseConstraint is null
      ? null
      : TypeConversionMap.GetBuiltInTryConversion(slot.BaseConstraint, raw, $"__parsed_{slot.Id}");
    if (builtin is not null && slot.NumberClr is null && !IsPlainString(slot))
    {
      (string clr, string condition) = builtin.Value;
      stringBuilder.AppendLine($"{ind}{clr} __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}if ({raw} is null || !({condition}))");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __ok = false;");
      stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  {slot.VariableName} = __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}}}");
      return;
    }

    if (slot.ValueShape == ValueShape.Number && slot.BaseConstraint is not null)
    {
      (string clr, string condition) = TypeConversionMap.GetBuiltInTryConversion(slot.BaseConstraint, raw, $"__parsed_{slot.Id}")!.Value;
      stringBuilder.AppendLine($"{ind}{clr} __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}if ({raw} is null || !({condition}))");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __ok = false;");
      stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  {slot.VariableName} = __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}}}");
      return;
    }

    stringBuilder.AppendLine($"{ind}{slot.VariableName} = {raw}!;");
  }

  private static void EmitAssignListFromStrings(StringBuilder stringBuilder, Slot slot, string list, Fail fail, int indent)
  {
    string ind = new(' ', indent);
    if (slot.Unresolved)
    {
      EmitAssignUnresolved(stringBuilder, slot, ind);
      return;
    }

    if (slot.ValueShape == ValueShape.TextList && IsPlainString(slot))
    {
      stringBuilder.AppendLine($"{ind}{slot.VariableName} = [.. {list}];");
      return;
    }

    if (slot.ValueShape == ValueShape.EnumList && slot.EnumTypeName is not null)
    {
      stringBuilder.AppendLine($"{ind}global::TimeWarp.Nuru.EnumTypeConverter<{slot.EnumTypeName}> __enumList_{slot.Id} = new();");
      stringBuilder.AppendLine($"{ind}{slot.EnumTypeName}[] __enumArr_{slot.Id} = new {slot.EnumTypeName}[{list}.Count];");
      stringBuilder.AppendLine($"{ind}for (int __ei = 0; __ei < {list}.Count; __ei++)");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  if (!__enumList_{slot.Id}.TryConvert({list}[__ei], out object? __enumObj))");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __ok = false;");
      string validValues = $"\" \" + __enumList_{slot.Id}.GetValidValuesMessage()";
      stringBuilder.AppendLine($"{ind}    {fail.Assign(validValues)}");
      stringBuilder.AppendLine($"{ind}    break;");
      stringBuilder.AppendLine($"{ind}  }}");
      stringBuilder.AppendLine($"{ind}  __enumArr_{slot.Id}[__ei] = ({slot.EnumTypeName})__enumObj!;");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}if (__ok) {slot.VariableName} = __enumArr_{slot.Id};");
      return;
    }

    string? elementClr = slot.BaseConstraint is null ? null : BuiltInElementParse.GetClrType(slot.BaseConstraint);
    if (elementClr is not null)
    {
      stringBuilder.AppendLine($"{ind}{elementClr}[] __typed_{slot.Id} = new {elementClr}[{list}.Count];");
      stringBuilder.AppendLine($"{ind}for (int __ni = 0; __ni < {list}.Count; __ni++)");
      stringBuilder.AppendLine($"{ind}{{");
      BuiltInElementParse.TryEmit(
        stringBuilder,
        ind + "  ",
        slot.BaseConstraint!,
        $"{list}[__ni]",
        $"__parsed_{slot.Id}",
        ["__ok = false;", fail.Assign(), "break;"]);
      stringBuilder.AppendLine($"{ind}  __typed_{slot.Id}[__ni] = __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}if (__ok) {slot.VariableName} = __typed_{slot.Id};");
      return;
    }

    if (slot.ValueShape == ValueShape.NumberList && slot.BaseConstraint is not null && slot.NumberClr is not null)
    {
      stringBuilder.AppendLine($"{ind}{slot.NumberClr}[] __numArr_{slot.Id} = new {slot.NumberClr}[{list}.Count];");
      stringBuilder.AppendLine($"{ind}for (int __ni = 0; __ni < {list}.Count; __ni++)");
      stringBuilder.AppendLine($"{ind}{{");
      (string clr, string condition) = TypeConversionMap.GetBuiltInTryConversion(slot.BaseConstraint, $"{list}[__ni]", $"__parsed_{slot.Id}")!.Value;
      _ = clr;
      stringBuilder.AppendLine($"{ind}  {slot.NumberClr} __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}  if (!({condition}))");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __ok = false;");
      stringBuilder.AppendLine($"{ind}    {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}    break;");
      stringBuilder.AppendLine($"{ind}  }}");
      stringBuilder.AppendLine($"{ind}  __numArr_{slot.Id}[__ni] = __parsed_{slot.Id};");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}if (__ok) {slot.VariableName} = __numArr_{slot.Id};");
      return;
    }

    stringBuilder.AppendLine($"{ind}{slot.VariableName} = [.. {list}];");
  }

  private static void EmitAssignUnresolved(StringBuilder stringBuilder, Slot slot, string ind)
  {
    stringBuilder.AppendLine($"{ind}// NURU_S010: no conversion for type constraint '{slot.BaseConstraint}'.");
    stringBuilder.AppendLine($"{ind}{slot.VariableName} = default!;");
  }

  private static void EmitSpecialParse(StringBuilder stringBuilder, Slot slot, string raw, Fail fail, int indent)
  {
    string ind = new(' ', indent);
    string constraint = slot.BaseConstraint!.ToLowerInvariant();
    stringBuilder.AppendLine($"{ind}if ({raw} is null)");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __ok = false;");
    stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine($"{ind}else");
    stringBuilder.AppendLine($"{ind}{{");
    if (constraint == "uri")
    {
      stringBuilder.AppendLine($"{ind}  if (!global::System.Uri.TryCreate({raw}, global::System.UriKind.RelativeOrAbsolute, out global::System.Uri? __uri_{slot.Id}) || __uri_{slot.Id} is null)");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __ok = false;");
      stringBuilder.AppendLine($"{ind}    {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}  }}");
      stringBuilder.AppendLine($"{ind}  else");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    {slot.VariableName} = __uri_{slot.Id};");
      stringBuilder.AppendLine($"{ind}  }}");
    }
    else if (constraint == "fileinfo")
    {
      stringBuilder.AppendLine($"{ind}  try");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    {slot.VariableName} = new global::System.IO.FileInfo({raw});");
      stringBuilder.AppendLine($"{ind}  }}");
      stringBuilder.AppendLine($"{ind}  catch (global::System.Exception)");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __ok = false;");
      stringBuilder.AppendLine($"{ind}    {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}  }}");
    }
    else
    {
      stringBuilder.AppendLine($"{ind}  try");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    {slot.VariableName} = new global::System.IO.DirectoryInfo({raw});");
      stringBuilder.AppendLine($"{ind}  }}");
      stringBuilder.AppendLine($"{ind}  catch (global::System.Exception)");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __ok = false;");
      stringBuilder.AppendLine($"{ind}    {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}  }}");
    }

    stringBuilder.AppendLine($"{ind}}}");
  }
}
