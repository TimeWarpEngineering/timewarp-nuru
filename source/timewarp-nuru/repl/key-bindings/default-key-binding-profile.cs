#region Purpose
// Default PSReadLine-compatible key binding profile shipped with Nuru.
#endregion

#region Design
// Linux reports Ctrl+_ as Ctrl+D7 and Ctrl+J as Ctrl+Enter. Alt+P/N jump to the first/newest
// history positions and Alt+M shows completions. Keep OEM aliases for terminals that emit them.
// Mirrors PSReadLine's function set, plus Emacs-style Ctrl aliases for the same functions, so users
// coming from PowerShell get familiar behavior. Enter submits; Shift+Enter inserts a line
// break instead of submitting. This is the profile a REPL uses unless configuration selects another.
// Oem7 is the quote key. Alt+M shows completions even when Alt+quote has no key code.
// Ctrl+M and Ctrl+J are exit keys with Enter because terminals deliver them as Enter and newline.
// Ctrl+H is an alternative backspace.
#endregion

namespace TimeWarp.Nuru;

public sealed class DefaultKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "Default";

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader) =>
    KeyBindingCatalog.Bind(Name, replConsoleReader);

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None),
    (ConsoleKey.M, ConsoleModifiers.Control),
    (ConsoleKey.J, ConsoleModifiers.Control),
    (ConsoleKey.Enter, ConsoleModifiers.Control),
  ];
}
