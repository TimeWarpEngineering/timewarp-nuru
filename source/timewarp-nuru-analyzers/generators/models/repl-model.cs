#region Purpose
// Generator model for the REPL (Read-Eval-Print Loop) mode configuration options.
#endregion

#region Design
// - `Default` is prompt `> `, continuation `... `, exit commands exit/quit/q, history 100, highlighting and
//   auto-complete on, and no auto-start when no args are given.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ReplModel(
  string Prompt,
  string ContinuationPrompt,
  EquatableArray<string> ExitCommands,
  int HistorySize,
  bool EnableSyntaxHighlighting,
  bool EnableAutoComplete,
  bool AutoStartWhenEmpty)
{
  public static readonly ReplModel Default = new(
    Prompt: "> ",
    ContinuationPrompt: "... ",
    ExitCommands: ["exit", "quit", "q"],
    HistorySize: 100,
    EnableSyntaxHighlighting: true,
    EnableAutoComplete: true,
    AutoStartWhenEmpty: false);
}
