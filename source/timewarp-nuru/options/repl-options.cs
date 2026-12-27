#region Purpose
// Configuration options for REPL mode: prompt, history, key bindings, and display behavior.
#endregion

#region Design
// tests/Directory.Build.targets sets TimeWarp.Nuru.DisableHistoryByDefault to disable persistence
// by default in test hosts, while apps keep PersistHistory set to true by default.
// The AddRepl lambda runs at run time and populates this object, which the generated REPL uses
// directly. The one exception is AutoStartWhenEmpty: ReplOptionsExtractor reads it at compile
// time because it decides whether the generated default route starts the REPL, so it must be a
// constant assignment. History is persisted owner-only and HistoryIgnorePatterns is best-effort,
// so secrets are never promised to stay out of history. KeyBindingProfile is typed object because
// the profile interface lives in the REPL layer that this options type does not reference.
// ContinuationPrompt (null uses the default) shows when the user adds a line with Shift+Enter without
// executing; WelcomeMessage and GoodbyeMessage disable with null. HistoryFilePath null uses
// ~/.nuru/history/<app>; on Unix new directories are 0700 and the file 0600, on Windows the file inherits
// the user-profile ACLs. HistoryIgnorePatterns support * (any characters) and ? (one character); null or
// empty saves everything, and the default covers common secret shapes plus clear-history. For hard control
// set PersistHistory to false or point HistoryFilePath at a path with suitable ACLs. KeyBindingProfileName
// (Default, Emacs, Vi, VSCode) is ignored when KeyBindingProfile is set; while it stays Default and no
// profile is set, the REPL loads JSON from NURU_KEYBINDINGS, then ./.nuru/keybindings.json, then
// ~/.nuru/keybindings.json (KeyBindingConfigLoader); another name skips that search. KeyBindingProfile must
// implement IKeyBindingProfile from TimeWarp.Nuru.Repl (usually via CustomKeyBindingProfile). PromptColor is
// any ANSI sequence and applies only when EnableColors is true.
#endregion

namespace TimeWarp.Nuru;

public class ReplOptions
{
  public string Prompt { get; set; } = "> ";

  public string? ContinuationPrompt { get; set; } = ">> ";

  public string? WelcomeMessage { get; set; } = "TimeWarp.Nuru REPL Mode. Type 'help' for commands, 'exit' to quit.";

  public string? GoodbyeMessage { get; set; } = "Goodbye!";

  public bool PersistHistory { get; set; } =
    !AppContext.TryGetSwitch("TimeWarp.Nuru.DisableHistoryByDefault", out bool disabled) || !disabled;

  public string? HistoryFilePath { get; set; }

  public int MaxHistorySize { get; set; } = 1000;

  public bool ContinueOnError { get; set; } = true;

  public bool ShowExitCode { get; set; }

  public bool EnableColors { get; set; } = true;

  public string PromptColor { get; set; } = "\x1b[32m";

  public bool ShowTiming { get; set; } = true;

  public bool EnableArrowHistory { get; set; } = true;

  public IList<string>? HistoryIgnorePatterns { get; init; } =
  [
    "*password*",
    "*secret*",
    "*token*",
    "*apikey*",
    "*api_key*",
    "*api-key*",
    "*credential*",
    "*bearer*",
    "*authorization*",
    "*sk-*",
    "clear-history"
  ];

  public string KeyBindingProfileName { get; set; } = "Default";

  public object? KeyBindingProfile { get; set; }

  public bool AutoStartWhenEmpty { get; set; }
}
