#region Purpose
// String helpers shared by the emitters, chiefly escaping text for embedding in generated string literals.
#endregion

#region Design
// - Escape order matters: the backslash replacement runs first so the escapes it introduces for other
//   characters are not re-escaped.
// - U+0085, U+2028 and U+2029 are escaped because C# treats them as line terminators that would break a
//   string literal.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class EmitterStringUtils
{
  public static string EscapeForStringLiteral(string value) =>
    value
      .Replace("\\", "\\\\", StringComparison.Ordinal)
      .Replace("\"", "\\\"", StringComparison.Ordinal)
      .Replace("\n", "\\n", StringComparison.Ordinal)
      .Replace("\r", "\\r", StringComparison.Ordinal)
      .Replace("\t", "\\t", StringComparison.Ordinal)
      .Replace("\u0085", "\\u0085", StringComparison.Ordinal)
      .Replace("\u2028", "\\u2028", StringComparison.Ordinal)
      .Replace("\u2029", "\\u2029", StringComparison.Ordinal);
}
