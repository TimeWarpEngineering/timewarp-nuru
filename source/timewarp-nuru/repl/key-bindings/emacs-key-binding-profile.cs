#region Purpose
// Emacs/GNU Readline-style key binding profile built on Ctrl-based navigation.
#endregion

#region Design
// Linux reports Ctrl+_ as Ctrl+D7 and Ctrl+J as Ctrl+Enter. Alt+P/N jump to the first/newest
// history positions and Alt+M shows completions. Keep OEM aliases for terminals that emit them.
// Follows GNU Readline conventions: Ctrl+A/E/B/F navigation, Ctrl+K/U/W kill operations. Ctrl+D
// deletes a character or, on an empty line, signals EOF through the reader's exit flag rather than
// through exit-key membership. Ctrl+M and Ctrl+J are exit keys because terminals deliver them as
// Enter and newline.
// Arrow keys are intentionally omitted to keep pure Emacs/readline conventions; a custom profile
// can add them for a hybrid. Ctrl+Z and Ctrl+_ both undo (Ctrl+_ is the canonical Emacs chord).
// Ctrl+H is backspace; Alt+. and Alt+_ yank the last argument.
#endregion

namespace TimeWarp.Nuru;

public sealed class EmacsKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "Emacs";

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
