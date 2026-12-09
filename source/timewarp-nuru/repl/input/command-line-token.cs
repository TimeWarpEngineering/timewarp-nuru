#region Purpose
// A positioned token of REPL input produced for syntax highlighting.
#endregion

namespace TimeWarp.Nuru;

internal sealed class CommandLineToken
{
  public string Text { get; }
  public ReplTokenType ReplTokenType { get; }
  public int Start { get; }
  public int End { get; }

  public CommandLineToken(string text, ReplTokenType replTokenType, int start, int end)
  {
    Text = text;
    ReplTokenType = replTokenType;
    Start = start;
    End = end;
  }

  public int Length => End - Start;
}
