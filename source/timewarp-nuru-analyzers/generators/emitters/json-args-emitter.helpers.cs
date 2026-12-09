#region Purpose
// Shared naming, type, and escaping helpers for the JSON args emitter.
#endregion

#region Design
// - Pattern text is embedded in generated interpolated strings, so braces are doubled to keep `{env}`
//   literal.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private static string Expected(string? constraint, ValueShape valueShape, string? enumType)
  {
    if (valueShape is ValueShape.Enum or ValueShape.EnumList)
      return enumType ?? constraint ?? "enum";

    if (valueShape == ValueShape.Bool)
      return "bool";

    if (valueShape is ValueShape.Number or ValueShape.NumberList)
      return constraint ?? "number";

    if (valueShape is ValueShape.TextList)
      return constraint is null ? "string array" : constraint + " array";

    return constraint ?? "string";
  }

  private static bool IsPlainString(Slot slot)
  {
    if (slot.ValueShape is not (ValueShape.Text or ValueShape.TextList))
      return false;

    if (slot.CustomConverterDefinition is not null || slot.EnumTypeName is not null)
      return false;

    if (slot.BaseConstraint?.Equals("string", StringComparison.OrdinalIgnoreCase) == false)
      return false;

    return true;
  }

  private static bool IsSpecialParse(string constraint)
  {
    return constraint.ToLowerInvariant() is "uri" or "fileinfo" or "directoryinfo";
  }

  private static bool IsBoolName(string? name)
  {
    if (name is null)
      return false;

    string trimmed = StripQuestion(name) ?? name;
    return trimmed.Equals("bool", StringComparison.OrdinalIgnoreCase)
      || trimmed.Equals("boolean", StringComparison.OrdinalIgnoreCase)
      || trimmed.EndsWith("System.Boolean", StringComparison.Ordinal);
  }

  private static string? NumberClr(string? constraint)
  {
    if (constraint is null)
      return null;

    return constraint.ToLowerInvariant() switch
    {
      "int" or "int32" => "int",
      "long" or "int64" => "long",
      "short" or "int16" => "short",
      "byte" => "byte",
      "sbyte" => "sbyte",
      "ushort" or "uint16" => "ushort",
      "uint" or "uint32" => "uint",
      "ulong" or "uint64" => "ulong",
      "float" or "single" => "float",
      "double" => "double",
      "decimal" => "decimal",
      _ => null
    };
  }

  private static string? TryGetCall(Slot slot, string element, string outDecl)
  {
    string? keyword = slot.NumberKeyword;
    if (keyword is null)
      return null;

    string method = keyword switch
    {
      "int" => "TryGetInt32",
      "long" => "TryGetInt64",
      "short" => "TryGetInt16",
      "byte" => "TryGetByte",
      "sbyte" => "TryGetSByte",
      "ushort" => "TryGetUInt16",
      "uint" => "TryGetUInt32",
      "ulong" => "TryGetUInt64",
      "float" => "TryGetSingle",
      "double" => "TryGetDouble",
      "decimal" => "TryGetDecimal",
      _ => "TryGetDouble"
    };
    return $"{element}.{method}(out {outDecl})";
  }

  private static string TryGetDiscard(Slot slot, string element)
  {
    string? keyword = slot.NumberKeyword ?? "int";
    string method = keyword switch
    {
      "int" => "TryGetInt32",
      "long" => "TryGetInt64",
      "short" => "TryGetInt16",
      "byte" => "TryGetByte",
      "sbyte" => "TryGetSByte",
      "ushort" => "TryGetUInt16",
      "uint" => "TryGetUInt32",
      "ulong" => "TryGetUInt64",
      "float" => "TryGetSingle",
      "double" => "TryGetDouble",
      "decimal" => "TryGetDecimal",
      _ => "TryGetInt32"
    };
    return $"{element}.{method}(out _)";
  }

  private static CustomConverterDefinition? FindConverter(string? constraint, ImmutableArray<CustomConverterDefinition> converters) =>
    converters.IsDefaultOrEmpty ? null : CustomConverterMatcher.Find(constraint, converters);

  private static string? StripQuestion(string? typeName)
  {
    if (typeName is null)
      return null;

    return typeName.EndsWith('?', StringComparison.Ordinal) ? typeName[..^1] : typeName;
  }

  private static string UnwrapElement(string typeName)
  {
    string name = StripQuestion(typeName) ?? typeName;
    if (name.EndsWith("[]", StringComparison.Ordinal))
      return name[..^2];

    int start = name.IndexOf('<', StringComparison.Ordinal);
    int end = name.LastIndexOf('>', StringComparison.Ordinal);
    if (start >= 0 && end > start)
      return name[(start + 1)..end];

    return name;
  }

  internal static string OptionSlotId(RouteDefinition routeDefinition, OptionDefinition optionDefinition)
  {
    HashSet<string> ids = [with(StringComparer.Ordinal)];
    foreach (ParameterDefinition parameterDefinition in routeDefinition.Parameters)
      AllocId(parameterDefinition.Name, ids);

    foreach (OptionDefinition candidateOptionDefinition in routeDefinition.Options)
    {
      string key = candidateOptionDefinition.LongForm ?? candidateOptionDefinition.ShortForm ?? "option";
      string id = AllocId(key, ids);
      if (ReferenceEquals(candidateOptionDefinition, optionDefinition))
        return id;
    }

    return AllocId(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "option", ids);
  }

  private static string AllocId(string key, HashSet<string> ids)
  {
    StringBuilder stringBuilder = new();
    foreach (char c in key)
    {
      stringBuilder.Append(char.IsLetterOrDigit(c) ? c : '_');
    }

    if (stringBuilder.Length == 0 || char.IsDigit(stringBuilder[0]))
      stringBuilder.Insert(0, '_');

    string id = stringBuilder.ToString();
    if (ids.Add(id))
      return id;

    int n = 2;
    while (!ids.Add(id + "_" + n))
      n++;

    return id + "_" + n;
  }

  private static string[] GroupWords(RouteDefinition routeDefinition)
  {
    if (string.IsNullOrEmpty(routeDefinition.GroupPrefix))
      return [];

    return routeDefinition.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);
  }

  private static int ReservedAfter(List<SegmentDefinition> segments, int index, bool aliasMode)
  {
    int count = 0;
    for (int i = index + 1; i < segments.Count; i++)
    {
      if (!aliasMode && segments[i] is LiteralDefinition)
        count++;

      if (segments[i] is EndOfOptionsSeparatorDefinition)
        count++;
    }

    return count;
  }

  private static string FlagCondition(OptionDefinition optionDefinition)
  {
    string? longCheck = optionDefinition.LongForm is not null
      ? $"routeArgs[__i] == \"--{Escape(optionDefinition.LongForm)}\""
      : null;
    string? shortCheck = optionDefinition.ShortForm is not null
      ? $"routeArgs[__i] == \"-{Escape(optionDefinition.ShortForm)}\""
      : null;
    return (longCheck, shortCheck) switch
    {
      (not null, not null) => $"{longCheck} || {shortCheck}",
      (not null, null) => longCheck,
      (null, not null) => shortCheck!,
      _ => "false"
    };
  }

  private static string Escape(string value) => EmitterStringUtils.EscapeForStringLiteral(value);

  private static string ForInterpolation(string alreadyEscaped) =>
    alreadyEscaped.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal);
}
