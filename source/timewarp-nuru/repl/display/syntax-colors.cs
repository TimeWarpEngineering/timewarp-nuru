#region Purpose
// Color constants for REPL syntax highlighting, based on PSReadLine's scheme.
#endregion

#region Design
// Values are ANSI escape sequences following PSReadLine's default scheme. Each constant names a
// token role (command, string, number, operator, error, prediction, selection, ...); display code
// picks colors by role so the palette can change in one place.
#endregion

namespace TimeWarp.Nuru;

public static class SyntaxColors
{
  public const string CommandColor = AnsiColors.BrightYellow;

  public const string CommentColor = AnsiColors.Green;

  public const string ContinuationPromptColor = AnsiColors.White;

  public const string DefaultTokenColor = AnsiColors.White;

  public const string EmphasisColor = AnsiColors.BrightCyan;

  public const string ErrorColor = AnsiColors.BrightRed;

  public const string InlinePredictionColor = "\x1b[97;2;3m";

  public const string KeywordColor = AnsiColors.BrightGreen;

  public const string ListPredictionColor = AnsiColors.Yellow;

  public const string ListPredictionSelectedColor = "\x1b[48;5;238m";

  public const string ListPredictionTooltipColor = "\x1b[97;2;3m";

  public const string MemberColor = AnsiColors.White;

  public const string NumberColor = AnsiColors.BrightWhite;

  public const string OperatorColor = AnsiColors.Gray;

  public const string ParameterColor = AnsiColors.Gray;

  public const string SelectionColor = "\x1b[30;47m";

  public const string StringColor = AnsiColors.Cyan;

  public const string TypeColor = AnsiColors.White;

  public const string VariableColor = AnsiColors.BrightGreen;
}
