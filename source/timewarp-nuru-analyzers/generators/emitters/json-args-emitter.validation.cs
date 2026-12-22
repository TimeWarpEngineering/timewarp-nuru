#region Purpose
// Emits JSON unknown-key, kind-gate, required-option, and fill code.
#endregion

#region Design
// - A typed ID member is written as a JSON string by its own converter.
// - Absent keys leave flags false and repeated options empty, matching the argv matcher; other absent keys
//   keep the property or parameter default.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private static void EmitUnknownKeys(StringBuilder stringBuilder, List<Slot> slots, string pattern, int indent)
  {
    pattern = ForInterpolation(pattern);
    string ind = new(' ', indent);
    string known = slots.Count == 0
      ? "(none)"
      : string.Join(", ", slots.Select(slot => slot.Key).Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal));
    known = ForInterpolation(Escape(known));
    Fail unknownFail = new("UnknownKey", "__prop.Key", $"$\"Error: Unknown key '{{__prop.Key}}' for '{pattern}'. Known names: {known}.\"");
    stringBuilder.AppendLine($"{ind}if (__ok && __litOk)");
    stringBuilder.AppendLine($"{ind}{{");
    if (slots.Count == 0)
    {
      stringBuilder.AppendLine($"{ind}  foreach (global::System.Collections.Generic.KeyValuePair<string, global::System.Text.Json.JsonElement> __prop in __jsonMap)");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __ok = false;");
      stringBuilder.AppendLine($"{ind}    {unknownFail.Assign()}");
      stringBuilder.AppendLine($"{ind}    break;");
      stringBuilder.AppendLine($"{ind}  }}");
    }
    else
    {
      string arms = string.Join(" or ", slots.Select(slot => slot.Key).Distinct(StringComparer.Ordinal).Select(k => $"\"{Escape(k)}\""));
      stringBuilder.AppendLine($"{ind}  foreach (global::System.Collections.Generic.KeyValuePair<string, global::System.Text.Json.JsonElement> __prop in __jsonMap)");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    if (__prop.Key is not ({arms}))");
      stringBuilder.AppendLine($"{ind}    {{");
      stringBuilder.AppendLine($"{ind}      __ok = false;");
      stringBuilder.AppendLine($"{ind}      {unknownFail.Assign()}");
      stringBuilder.AppendLine($"{ind}      break;");
      stringBuilder.AppendLine($"{ind}    }}");
      stringBuilder.AppendLine($"{ind}  }}");
    }

    stringBuilder.AppendLine($"{ind}}}");
  }

  private static void EmitKindGates(StringBuilder stringBuilder, List<Slot> slots, string pattern, int indent)
  {
    string ind = new(' ', indent);
    stringBuilder.AppendLine($"{ind}if (__ok && __litOk)");
    stringBuilder.AppendLine($"{ind}{{");
    foreach (Slot slot in slots)
    {
      stringBuilder.AppendLine($"{ind}  if (__ok && !__av_{slot.Id} && __jsonMap.TryGetValue(\"{Escape(slot.Key)}\", out global::System.Text.Json.JsonElement __el_{slot.Id}))");
      stringBuilder.AppendLine($"{ind}  {{");
      EmitKindGate(stringBuilder, slot, pattern, indent + 4);
      stringBuilder.AppendLine($"{ind}  }}");
    }

    stringBuilder.AppendLine($"{ind}}}");
  }

  private static void EmitKindGate(StringBuilder stringBuilder, Slot slot, string pattern, int indent)
  {
    pattern = ForInterpolation(pattern);
    string ind = new(' ', indent);
    string element = $"__el_{slot.Id}";
    string expected = Escape(slot.ExpectedType);
    Fail fail = new("WrongType", KeyLiteral(slot.Key), $"$\"Error: Key '{Escape(slot.Key)}' for '{pattern}' has the wrong JSON type. Expected {expected}.\"");
    if (slot.IsNullable)
    {
      stringBuilder.AppendLine($"{ind}if ({element}.ValueKind == global::System.Text.Json.JsonValueKind.Null)");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      EmitKindGateCore(stringBuilder, slot, element, fail, indent + 2);
      stringBuilder.AppendLine($"{ind}}}");
    }
    else
    {
      stringBuilder.AppendLine($"{ind}if ({element}.ValueKind == global::System.Text.Json.JsonValueKind.Null)");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __ok = false;");
      stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
      stringBuilder.AppendLine($"{ind}}}");
      stringBuilder.AppendLine($"{ind}else");
      stringBuilder.AppendLine($"{ind}{{");
      EmitKindGateCore(stringBuilder, slot, element, fail, indent + 2);
      stringBuilder.AppendLine($"{ind}}}");
    }
  }

  private static void EmitKindGateCore(StringBuilder stringBuilder, Slot slot, string element, Fail fail, int indent)
  {
    string ind = new(' ', indent);
    switch (slot.ValueShape)
    {
      case ValueShape.Bool:
        stringBuilder.AppendLine($"{ind}if ({element}.ValueKind is not (global::System.Text.Json.JsonValueKind.True or global::System.Text.Json.JsonValueKind.False))");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}}}");
        break;

      case ValueShape.Number:
        string tryGet = TryGetCall(slot, element, "global::System.Index _unused") ?? "false";
        stringBuilder.AppendLine($"{ind}if ({element}.ValueKind != global::System.Text.Json.JsonValueKind.Number || !{TryGetDiscard(slot, element)})");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}}}");
        _ = tryGet;
        break;

      case ValueShape.Text:
      case ValueShape.Enum:
        stringBuilder.AppendLine($"{ind}if ({element}.ValueKind != global::System.Text.Json.JsonValueKind.String)");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}}}");
        if (slot.ValueShape == ValueShape.Enum && slot.EnumTypeName is not null)
        {
          stringBuilder.AppendLine($"{ind}else");
          stringBuilder.AppendLine($"{ind}{{");
          stringBuilder.AppendLine($"{ind}  global::TimeWarp.Nuru.EnumTypeConverter<{slot.EnumTypeName}> __enumGate_{slot.Id} = new();");
          stringBuilder.AppendLine($"{ind}  if (!__enumGate_{slot.Id}.TryConvert({element}.GetString(), out _))");
          stringBuilder.AppendLine($"{ind}  {{");
          stringBuilder.AppendLine($"{ind}    __ok = false;");
          string validValues = $"\" \" + __enumGate_{slot.Id}.GetValidValuesMessage()";
          stringBuilder.AppendLine($"{ind}    {fail.Assign(validValues)}");
          stringBuilder.AppendLine($"{ind}  }}");
          stringBuilder.AppendLine($"{ind}}}");
        }

        break;

      case ValueShape.TextList:
      case ValueShape.NumberList:
      case ValueShape.EnumList:
        stringBuilder.AppendLine($"{ind}if ({element}.ValueKind != global::System.Text.Json.JsonValueKind.Array)");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}}}");
        stringBuilder.AppendLine($"{ind}else");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  foreach (global::System.Text.Json.JsonElement __item in {element}.EnumerateArray())");
        stringBuilder.AppendLine($"{ind}  {{");
        if (IsBoolName(slot.BaseConstraint))
        {
          stringBuilder.AppendLine($"{ind}    if (__item.ValueKind is not (global::System.Text.Json.JsonValueKind.True or global::System.Text.Json.JsonValueKind.False))");
        }
        else if (slot.ValueShape == ValueShape.TextList || slot.ValueShape == ValueShape.EnumList)
        {
          stringBuilder.AppendLine($"{ind}    if (__item.ValueKind != global::System.Text.Json.JsonValueKind.String)");
        }
        else
        {
          stringBuilder.AppendLine($"{ind}    if (__item.ValueKind != global::System.Text.Json.JsonValueKind.Number || !{TryGetDiscard(slot, "__item")})");
        }

        stringBuilder.AppendLine($"{ind}    {{");
        stringBuilder.AppendLine($"{ind}      __ok = false;");
        stringBuilder.AppendLine($"{ind}      {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}      break;");
        stringBuilder.AppendLine($"{ind}    }}");
        if (slot.ValueShape == ValueShape.EnumList && slot.EnumTypeName is not null)
        {
          stringBuilder.AppendLine($"{ind}    else");
          stringBuilder.AppendLine($"{ind}    {{");
          stringBuilder.AppendLine($"{ind}      global::TimeWarp.Nuru.EnumTypeConverter<{slot.EnumTypeName}> __enumItem_{slot.Id} = new();");
          stringBuilder.AppendLine($"{ind}      if (!__enumItem_{slot.Id}.TryConvert(__item.GetString(), out _))");
          stringBuilder.AppendLine($"{ind}      {{");
          stringBuilder.AppendLine($"{ind}        __ok = false;");
          string validValues = $"\" \" + __enumItem_{slot.Id}.GetValidValuesMessage()";
          stringBuilder.AppendLine($"{ind}        {fail.Assign(validValues)}");
          stringBuilder.AppendLine($"{ind}        break;");
          stringBuilder.AppendLine($"{ind}      }}");
          stringBuilder.AppendLine($"{ind}    }}");
        }

        stringBuilder.AppendLine($"{ind}  }}");
        stringBuilder.AppendLine($"{ind}}}");
        break;

      case ValueShape.Json:
        string accepted = slot.OptionDefinition?.IsJsonStringValue == true
          ? "global::System.Text.Json.JsonValueKind.String"
          : "(global::System.Text.Json.JsonValueKind.Object or global::System.Text.Json.JsonValueKind.Array)";
        stringBuilder.AppendLine($"{ind}if ({element}.ValueKind is not {accepted})");
        stringBuilder.AppendLine($"{ind}{{");
        stringBuilder.AppendLine($"{ind}  __ok = false;");
        stringBuilder.AppendLine($"{ind}  {fail.Assign()}");
        stringBuilder.AppendLine($"{ind}}}");
        break;
    }
  }

  private static void EmitRequiredOptions(StringBuilder stringBuilder, List<Slot> slots, string pattern, int indent)
  {
    string ind = new(' ', indent);
    stringBuilder.AppendLine($"{ind}if (__ok && __litOk)");
    stringBuilder.AppendLine($"{ind}{{");
    foreach (Slot slot in slots.Where(eachSlot => eachSlot.IsOption))
    {
      if (slot.RequiredFlag)
      {
        stringBuilder.AppendLine($"{ind}  if (!__av_{slot.Id})");
        stringBuilder.AppendLine($"{ind}  {{");
        stringBuilder.AppendLine($"{ind}    if (!__jsonMap.TryGetValue(\"{Escape(slot.Key)}\", out global::System.Text.Json.JsonElement __flagEl_{slot.Id}) || __flagEl_{slot.Id}.ValueKind != global::System.Text.Json.JsonValueKind.True)");
        stringBuilder.AppendLine($"{ind}    {{");
        stringBuilder.AppendLine($"{ind}      __ok = false;");
        stringBuilder.AppendLine($"{ind}      {MissingValue(slot, pattern).Assign()}");
        stringBuilder.AppendLine($"{ind}    }}");
        stringBuilder.AppendLine($"{ind}  }}");
      }
      else if (slot.Required)
      {
        stringBuilder.AppendLine($"{ind}  if (!__av_{slot.Id} && !__jsonMap.ContainsKey(\"{Escape(slot.Key)}\"))");
        stringBuilder.AppendLine($"{ind}  {{");
        stringBuilder.AppendLine($"{ind}    __ok = false;");
        stringBuilder.AppendLine($"{ind}    {MissingValue(slot, pattern).Assign()}");
        stringBuilder.AppendLine($"{ind}  }}");
      }
    }

    stringBuilder.AppendLine($"{ind}}}");
  }

  private static void EmitFill(StringBuilder stringBuilder, Slot slot, string pattern, int indent)
  {
    if (slot.VariableName is null)
      return;

    string patternLiteral = pattern;
    pattern = ForInterpolation(pattern);
    string ind = new(' ', indent);
    string expected = Escape(slot.ExpectedType);
    Fail jsonFail = new("WrongType", KeyLiteral(slot.Key), $"$\"Error: Key '{Escape(slot.Key)}' for '{pattern}' has the wrong JSON type. Expected {expected}.\"");
    Fail argvFail = new("InvalidValue", KeyLiteral(slot.Key), $"$\"Error: Invalid value for '{Escape(slot.Key)}' on '{pattern}'. Expected {expected}.\"");
    stringBuilder.AppendLine($"{ind}if (__av_{slot.Id})");
    stringBuilder.AppendLine($"{ind}{{");
    if (slot.ValueShape == ValueShape.Json)
    {
      string form = slot.OptionDefinition?.LongForm ?? slot.Key;
      stringBuilder.AppendLine($"{ind}  __ok = false;");
      Fail argvJsonFail = new("InvalidValue", KeyLiteral(slot.Key), $"\"Error: --{Escape(form)} is JSON. Pass it with --json-args.\"");
      stringBuilder.AppendLine($"{ind}  {argvJsonFail.Assign()}");
    }
    else if (slot.IsList)
    {
      EmitAssignListFromStrings(stringBuilder, slot, $"__al_{slot.Id}", argvFail, indent + 2);
    }
    else if (slot.IsFlag)
    {
      stringBuilder.AppendLine($"{ind}  {slot.VariableName} = true;");
    }
    else
    {
      EmitAssignScalarFromString(stringBuilder, slot, $"__ar_{slot.Id}", argvFail, indent + 2);
    }

    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine($"{ind}else if (__jsonMap.TryGetValue(\"{Escape(slot.Key)}\", out global::System.Text.Json.JsonElement __fill_{slot.Id}))");
    stringBuilder.AppendLine($"{ind}{{");
    EmitAssignFromJson(stringBuilder, slot, $"__fill_{slot.Id}", jsonFail, patternLiteral, indent + 2);
    stringBuilder.AppendLine($"{ind}}}");
  }

  private static string DefaultInitializer(Slot slot)
  {
    string? literal = slot.OptionDefinition?.DefaultValueLiteral ?? slot.ParameterDefinition?.DefaultValue;
    if (!string.IsNullOrEmpty(literal))
      return literal;

    return "default!";
  }
}
