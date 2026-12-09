#region Purpose
// Options that control which routes appear in help listings and how they are shown.
#endregion

#region Design
// The ConfigureHelp lambda is a compile-time contract: HelpOptionsExtractor reads assignments
// to these properties (and ExcludePatterns string literals) into HelpModel, and the generated
// help honors that model. A value computed at run time is therefore not seen by the generator.
// Everything defaults to hidden so help lists only user routes; REPL, completion and per-command
// help routes still work, they are just not listed. ExcludePatterns uses a settable collection so a
// lambda can assign a collection expression.
// - ShowPerCommandHelpRoutes hides routes like "blog --help?"; ShowReplCommandsInCli hides exit,
//   quit, q, clear, cls, clear-history, history, key-bindings and literal help from CLI --help (the
//   REPL help command still shows them); ShowCompletionRoutes hides __complete, --generate-completion
//   and --install-completion. All default to false.
// - ExcludePatterns takes route patterns where * matches any characters (for example "*-debug").
#endregion

namespace TimeWarp.Nuru;

public sealed class HelpOptions
{
  public bool ShowPerCommandHelpRoutes { get; set; }

  public bool ShowReplCommandsInCli { get; set; }

  public bool ShowCompletionRoutes { get; set; }

  [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA2227:Collection properties should be read only", Justification = "ConfigureHelp lambdas assign a collection expression.")]
  public IList<string>? ExcludePatterns { get; set; }

  internal static readonly HashSet<string> ReplCommandPatterns =
  [
    with(StringComparer.OrdinalIgnoreCase),
    "exit",
    "quit",
    "q",
    "clear",
    "cls",
    "clear-history",
    "history",
    "key-bindings",
    "help"
  ];

  internal static readonly string[] CompletionRoutePrefixes =
  [
    "__complete",
    "--generate-completion",
    "--install-completion"
  ];
}
