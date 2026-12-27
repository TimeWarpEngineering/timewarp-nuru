#region Purpose
// Color constants for REPL syntax highlighting, based on PSReadLine's scheme.
#endregion

#region Design
// Values are ANSI escape sequences following PSReadLine's default scheme. Each constant names a
// token role (command, string, number, operator, ...); display code
// picks colors by role so the palette can change in one place.
#endregion

namespace TimeWarp.Nuru;

public static class SyntaxColors
{
  public const string CommandColor = AnsiColors.BrightYellow;

  public const string DefaultTokenColor = AnsiColors.White;

  public const string KeywordColor = AnsiColors.BrightGreen;

  public const string NumberColor = AnsiColors.BrightWhite;

  public const string OperatorColor = AnsiColors.Gray;

  public const string ParameterColor = AnsiColors.Gray;

  public const string StringColor = AnsiColors.Cyan;
}
