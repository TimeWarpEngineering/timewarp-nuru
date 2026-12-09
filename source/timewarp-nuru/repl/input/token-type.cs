#region Purpose
// Enum of the token kinds REPL input is classified into.
#endregion

namespace TimeWarp.Nuru;

internal enum ReplTokenType
{
  Whitespace,
  Command,
  StringLiteral,
  Number,
  LongOption,
  ShortOption,
  Argument
}
