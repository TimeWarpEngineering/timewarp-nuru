#region Purpose
// Emits the per-route JSON attempt body, literal checks, and option scans.
#endregion

#region Design
// - An optional parameter that is absent stays absent; it is not an error.
// - Later literals still run after a failure; they clear `__litOk` on mismatch, so the failure is reported
//   only when the route's literals match.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private static List<string> LiteralWords(RouteDefinition routeDefinition)
  {
    List<string> words = [.. GroupWords(routeDefinition)];
    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      if (segmentDefinition is LiteralDefinition literalDefinition)
        words.Add(literalDefinition.Value);
      else if (segmentDefinition is EndOfOptionsSeparatorDefinition)
        words.Add("--");
    }

    return words;
  }

  private static void EmitAttemptBody(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    List<Slot> slots,
    string pattern,
    IReadOnlyList<string> prefix,
    bool aliasMode,
    bool bind,
    int indent)
  {
    string ind = new(' ', indent);
    stringBuilder.AppendLine($"{ind}int __end = global::System.Array.IndexOf(routeArgs, \"--\");");
    stringBuilder.AppendLine($"{ind}if (__end < 0) __end = routeArgs.Length;");
    stringBuilder.AppendLine($"{ind}global::System.Collections.Generic.HashSet<int> __consumed = new();");
    List<string> forms = [];
    foreach (Slot slot in slots)
    {
      if (slot.OptionDefinition?.LongForm is not null)
        forms.Add($"\"--{Escape(slot.OptionDefinition.LongForm)}\"");

      if (slot.OptionDefinition?.ShortForm is not null)
        forms.Add($"\"-{Escape(slot.OptionDefinition.ShortForm)}\"");
    }

    string formInit = forms.Count == 0 ? "" : string.Join(", ", forms);
    stringBuilder.AppendLine($"{ind}global::System.Collections.Generic.HashSet<string> __forms = new() {{ {formInit} }};");

    foreach (Slot slot in slots)
    {
      stringBuilder.AppendLine($"{ind}bool __av_{slot.Id} = false;");
      if (slot.IsList)
      {
        stringBuilder.AppendLine($"{ind}global::System.Collections.Generic.List<string> __al_{slot.Id} = new();");
      }
      else if (!slot.IsFlag)
      {
        stringBuilder.AppendLine($"{ind}string? __ar_{slot.Id} = null;");
      }
    }

    foreach (Slot slot in slots.Where(eachSlot => eachSlot.IsOption && eachSlot.OptionDefinition is not null))
    {
      EmitOptionScan(stringBuilder, slot, indent);
    }

    stringBuilder.AppendLine($"{ind}global::System.Collections.Generic.List<string> __positionalList = new();");
    stringBuilder.AppendLine($"{ind}for (int __i = 0; __i < routeArgs.Length; __i++)");
    stringBuilder.AppendLine($"{ind}{{");
    if (!routeDefinition.HasEndOfOptions)
    {
      stringBuilder.AppendLine($"{ind}  if (__i == __end && routeArgs[__i] == \"--\") continue;");
    }

    stringBuilder.AppendLine($"{ind}  if (__consumed.Contains(__i)) continue;");
    stringBuilder.AppendLine($"{ind}  __positionalList.Add(routeArgs[__i]);");
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine($"{ind}string[] __pos = [.. __positionalList];");
    stringBuilder.AppendLine($"{ind}int __pi = 0;");

    foreach (string word in prefix)
    {
      EmitLiteral(stringBuilder, word, indent);
    }

    List<SegmentDefinition> segments = [.. routeDefinition.SegmentsEquatableArray];
    for (int i = 0; i < segments.Count; i++)
    {
      int reserved = ReservedAfter(segments, i, aliasMode);
      switch (segments[i])
      {
        case LiteralDefinition literalDefinition when !aliasMode:
          stringBuilder.AppendLine($"{ind}if (__litOk)");
          stringBuilder.AppendLine($"{ind}{{");
          EmitLiteral(stringBuilder, literalDefinition.Value, indent + 2);
          stringBuilder.AppendLine($"{ind}}}");
          break;

        case ParameterDefinition parameterDefinition:
          Slot? slot = slots.FirstOrDefault(eachSlot => !eachSlot.IsOption && ReferenceEquals(eachSlot.ParameterDefinition, parameterDefinition));
          if (slot is null)
            break;

          stringBuilder.AppendLine($"{ind}if (__litOk && __ok)");
          stringBuilder.AppendLine($"{ind}{{");
          if (parameterDefinition.IsCatchAll)
          {
            stringBuilder.AppendLine($"{ind}  if (__pos.Length > __pi)");
            stringBuilder.AppendLine($"{ind}  {{");
            stringBuilder.AppendLine($"{ind}    __av_{slot.Id} = true;");
            stringBuilder.AppendLine($"{ind}    while (__pi < __pos.Length) __al_{slot.Id}.Add(__pos[__pi++]);");
            stringBuilder.AppendLine($"{ind}  }}");
          }
          else
          {
            stringBuilder.AppendLine($"{ind}  if (__pos.Length - __pi > {reserved})");
            stringBuilder.AppendLine($"{ind}  {{");
            stringBuilder.AppendLine($"{ind}    __av_{slot.Id} = true;");
            stringBuilder.AppendLine($"{ind}    __ar_{slot.Id} = __pos[__pi];");
            stringBuilder.AppendLine($"{ind}    __pi++;");
            stringBuilder.AppendLine($"{ind}  }}");
            stringBuilder.AppendLine($"{ind}  else if (!__jsonMap.ContainsKey(\"{Escape(slot.Key)}\"))");
            stringBuilder.AppendLine($"{ind}  {{");
            if (!slot.Required)
            {
              stringBuilder.AppendLine($"{ind}    // Optional parameter stays absent.");
            }
            else
            {
              Fail missingFail = new("MissingValue", KeyLiteral(slot.Key), $"\"Error: Missing required value '{Escape(slot.Key)}' for '{pattern}'.\"");
              stringBuilder.AppendLine($"{ind}    __ok = false;");
              stringBuilder.AppendLine($"{ind}    {missingFail.Assign()}");
            }

            stringBuilder.AppendLine($"{ind}  }}");
          }

          stringBuilder.AppendLine($"{ind}}}");
          break;

        case EndOfOptionsSeparatorDefinition:
          stringBuilder.AppendLine($"{ind}if (__litOk)");
          stringBuilder.AppendLine($"{ind}{{");
          stringBuilder.AppendLine($"{ind}  if (__pi >= __pos.Length || __pos[__pi] != \"--\")");
          stringBuilder.AppendLine($"{ind}  {{");
          stringBuilder.AppendLine($"{ind}    __ok = false;");
          stringBuilder.AppendLine($"{ind}    __litOk = false;");
          stringBuilder.AppendLine($"{ind}  }}");
          stringBuilder.AppendLine($"{ind}  else");
          stringBuilder.AppendLine($"{ind}  {{");
          stringBuilder.AppendLine($"{ind}    __pi++;");
          stringBuilder.AppendLine($"{ind}  }}");
          stringBuilder.AppendLine($"{ind}}}");
          break;
      }
    }

    stringBuilder.AppendLine($"{ind}if (__litOk && __pi != __pos.Length)");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __ok = false;");
    Fail unexpectedFail = new("UnexpectedArgument", "null", $"\"Error: Unexpected argument for '{pattern}'.\"");
    stringBuilder.AppendLine($"{ind}  {unexpectedFail.Assign()}");
    stringBuilder.AppendLine($"{ind}}}");

    EmitUnknownKeys(stringBuilder, slots, pattern, indent);
    EmitKindGates(stringBuilder, slots, pattern, indent);
    EmitRequiredOptions(stringBuilder, slots, pattern, indent);

    if (!bind)
    {
      foreach (Slot slot in slots)
      {
        if (slot.IsList)
        {
          stringBuilder.AppendLine($"{ind}_ = __al_{slot.Id}.Count;");
        }
        else if (!slot.IsFlag)
        {
          stringBuilder.AppendLine($"{ind}_ = __ar_{slot.Id};");
        }
      }
    }
    else
    {
      stringBuilder.AppendLine($"{ind}if (__ok)");
      stringBuilder.AppendLine($"{ind}{{");
      foreach (Slot slot in slots)
      {
        if (slot.OptionDefinition is not null && NeedsJsonSuppliedFlag(routeDefinition, slot.OptionDefinition))
        {
          stringBuilder.AppendLine($"{ind}  __supplied_{slot.Id} = __av_{slot.Id} || __jsonMap.ContainsKey(\"{Escape(slot.Key)}\");");
        }

        if (slot.VariableName is null)
          continue;

        EmitFill(stringBuilder, slot, pattern, indent + 2);
      }

      stringBuilder.AppendLine($"{ind}}}");
    }

    _ = routeDefinition;
  }

  private static void EmitLiteral(StringBuilder stringBuilder, string word, int indent)
  {
    string ind = new(' ', indent);
    string literal = Escape(word);
    stringBuilder.AppendLine($"{ind}if (__pi >= __pos.Length || !string.Equals(__pos[__pi], \"{literal}\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __ok = false;");
    stringBuilder.AppendLine($"{ind}  __litOk = false;");
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine($"{ind}else");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __pi++;");
    stringBuilder.AppendLine($"{ind}  __lit++;");
    stringBuilder.AppendLine($"{ind}}}");
  }

  private static void EmitOptionScan(StringBuilder stringBuilder, Slot slot, int indent)
  {
    OptionDefinition optionDefinition = slot.OptionDefinition!;
    string ind = new(' ', indent);
    stringBuilder.AppendLine($"{ind}for (int __i = 0; __i < __end; __i++)");
    stringBuilder.AppendLine($"{ind}{{");
    if (slot.IsFlag)
    {
      stringBuilder.AppendLine($"{ind}  if ({FlagCondition(optionDefinition)})");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __av_{slot.Id} = true;");
      stringBuilder.AppendLine($"{ind}    __consumed.Add(__i);");
      stringBuilder.AppendLine($"{ind}    break;");
      stringBuilder.AppendLine($"{ind}  }}");
    }
    else if (slot.IsList)
    {
      EmitEqualsArm(stringBuilder, optionDefinition, slot, indent + 2, repeated: true);
      stringBuilder.AppendLine($"{ind}  if ({FlagCondition(optionDefinition)})");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __av_{slot.Id} = true;");
      stringBuilder.AppendLine($"{ind}    __consumed.Add(__i);");
      stringBuilder.AppendLine($"{ind}    if (__i + 1 < __end && !__forms.Contains(routeArgs[__i + 1]))");
      stringBuilder.AppendLine($"{ind}    {{");
      stringBuilder.AppendLine($"{ind}      __al_{slot.Id}.Add(routeArgs[__i + 1]);");
      stringBuilder.AppendLine($"{ind}      __consumed.Add(__i + 1);");
      stringBuilder.AppendLine($"{ind}      __i++;");
      stringBuilder.AppendLine($"{ind}    }}");
      stringBuilder.AppendLine($"{ind}  }}");
    }
    else
    {
      EmitEqualsArm(stringBuilder, optionDefinition, slot, indent + 2, repeated: false);
      stringBuilder.AppendLine($"{ind}  if ({FlagCondition(optionDefinition)})");
      stringBuilder.AppendLine($"{ind}  {{");
      stringBuilder.AppendLine($"{ind}    __av_{slot.Id} = true;");
      stringBuilder.AppendLine($"{ind}    __consumed.Add(__i);");
      stringBuilder.AppendLine($"{ind}    if (__i + 1 < __end && !__forms.Contains(routeArgs[__i + 1]))");
      stringBuilder.AppendLine($"{ind}    {{");
      stringBuilder.AppendLine($"{ind}      __ar_{slot.Id} = routeArgs[__i + 1];");
      stringBuilder.AppendLine($"{ind}      __consumed.Add(__i + 1);");
      stringBuilder.AppendLine($"{ind}    }}");
      stringBuilder.AppendLine($"{ind}    break;");
      stringBuilder.AppendLine($"{ind}  }}");
    }

    stringBuilder.AppendLine($"{ind}}}");
  }

  private static void EmitEqualsArm(StringBuilder stringBuilder, OptionDefinition optionDefinition, Slot slot, int indent, bool repeated)
  {
    string ind = new(' ', indent);
    if (optionDefinition.LongForm is not null)
    {
      string prefix = "--" + optionDefinition.LongForm + "=";
      stringBuilder.AppendLine($"{ind}if (routeArgs[__i].StartsWith(\"{Escape(prefix)}\", global::System.StringComparison.Ordinal))");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __av_{slot.Id} = true;");
      stringBuilder.AppendLine($"{ind}  __consumed.Add(__i);");
      if (repeated)
      {
        stringBuilder.AppendLine($"{ind}  __al_{slot.Id}.Add(routeArgs[__i].Substring({prefix.Length}));");
      }
      else
      {
        stringBuilder.AppendLine($"{ind}  __ar_{slot.Id} = routeArgs[__i].Substring({prefix.Length});");
        stringBuilder.AppendLine($"{ind}  break;");
      }

      stringBuilder.AppendLine($"{ind}}}");
    }

    if (optionDefinition.ShortForm is not null)
    {
      string prefix = "-" + optionDefinition.ShortForm + "=";
      stringBuilder.AppendLine($"{ind}if (routeArgs[__i].StartsWith(\"{Escape(prefix)}\", global::System.StringComparison.Ordinal))");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  __av_{slot.Id} = true;");
      stringBuilder.AppendLine($"{ind}  __consumed.Add(__i);");
      if (repeated)
      {
        stringBuilder.AppendLine($"{ind}  __al_{slot.Id}.Add(routeArgs[__i].Substring({prefix.Length}));");
      }
      else
      {
        stringBuilder.AppendLine($"{ind}  __ar_{slot.Id} = routeArgs[__i].Substring({prefix.Length});");
        stringBuilder.AppendLine($"{ind}  break;");
      }

      stringBuilder.AppendLine($"{ind}}}");
    }
  }
}
