#region Purpose
// Generic route type converter that parses any enum case-insensitively and reports valid names on failure.
#endregion

#region Design
// Generated code instantiates EnumTypeConverter<T> directly for enum parameters and options, and
// the interpreter recognizes AddTypeConverter(new EnumTypeConverter<T>()) at compile time, so
// the class is public. Enum.IsDefined and the named-parts check reject numeric strings that do
// not map to a member, keeping input predictable. Name sets are cached per closed generic
// type rather than rebuilt per call.
// The constraint name is the enum type name (for example {level:LogLevel}); there is no alias. Non-[Flags]
// enums accept a name or a numeric string that maps to a defined member ("10" when Normal = 10) and reject
// undefined numbers ("999"). [Flags] enums accept only named members or comma-separated combinations
// ("Read,Write", whitespace around commas ignored) and reject raw numeric input ("12", "1,2"), so a
// defined name is never mistaken for a number (C# member names cannot be purely numeric). Failure messages
// list the valid values.
#endregion

namespace TimeWarp.Nuru;

public class EnumTypeConverter<TEnum> : IRouteTypeConverter where TEnum : struct, Enum
{
  public Type TargetType => typeof(TEnum);

  private static readonly bool IsFlagsEnum = typeof(TEnum).GetCustomAttribute<FlagsAttribute>() is not null;

  private static readonly HashSet<string> NameSet = new(Enum.GetNames<TEnum>(), StringComparer.OrdinalIgnoreCase);

  public string? ConstraintAlias => null;

  public bool TryConvert(string value, out object? result)
  {
    if (value is null || (!IsFlagsEnum && value.Contains(',', StringComparison.Ordinal)))
    {
      result = null;
      return false;
    }

    if (Enum.TryParse<TEnum>(value, ignoreCase: true, out TEnum enumValue))
    {
      if (IsFlagsEnum)
      {
        if (!IsAllNamedParts(value))
        {
          result = null;
          return false;
        }
      }
      else if (!Enum.IsDefined(enumValue))
      {
        result = null;
        return false;
      }

      result = enumValue;
      return true;
    }

    result = null;
    return false;
  }

  private static bool IsAllNamedParts(string value)
  {
    string[] parts = value.Split(',');
    foreach (string part in parts)
    {
      string trimmedPart = part.Trim();
      if (string.IsNullOrEmpty(trimmedPart) || !NameSet.Contains(trimmedPart))
      {
        return false;
      }
    }

    return true;
  }

  public string GetValidValuesMessage()
  {
    return $"Valid values are: {string.Join(", ", Enum.GetNames<TEnum>())}";
  }
}
