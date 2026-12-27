#region Purpose
// Options that control which routes appear in help listings and how they are shown.
#endregion

#region Design
// HelpOptionsExtractor reads compile-time constants into HelpModel for generated help.
// Runtime values, including individual ExcludePatterns entries, produce NURU_D001.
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
}
