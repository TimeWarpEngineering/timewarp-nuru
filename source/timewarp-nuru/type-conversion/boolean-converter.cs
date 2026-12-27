#region Purpose
// Single source of truth for parsing CLI-friendly boolean spellings (yes/no, on/off, 1/0,
// enabled/disabled).
#endregion

#region Design
// Generated code calls BooleanConverter.TryParse directly, so it must be public.
// Matching is case-insensitive and independent of culture.
#endregion

namespace TimeWarp.Nuru;

public static class BooleanConverter
{
  private static readonly HashSet<string> TrueValues =
  [
    with(StringComparer.OrdinalIgnoreCase),
    "true", "yes", "1", "on", "enabled"
  ];

  private static readonly HashSet<string> FalseValues =
  [
    with(StringComparer.OrdinalIgnoreCase),
    "false", "no", "0", "off", "disabled"
  ];

  public static bool TryParse(string value, out bool result)
  {
    if (TrueValues.Contains(value))
    {
      result = true;
      return true;
    }

    if (FalseValues.Contains(value))
    {
      result = false;
      return true;
    }

    result = false;
    return false;
  }

  public static bool Parse(string value) =>
    TryParse(value, out bool result) ? result : throw new FormatException($"Cannot parse '{value}' as a boolean value.");
}
