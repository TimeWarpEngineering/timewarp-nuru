#region Purpose
// Key binding profile following Visual Studio Code and modern IDE editing conventions.
#endregion

#region Design
// Maps IDE conventions onto the console editor: Ctrl+A selects all, where Default and Emacs use it
// for beginning of line. Ctrl+D is deliberately omitted as EOF because IDE terminals do not use it
// that way; Enter is the only accept-line chord.
// Windows-style editor conventions: arrows with modifiers, Ctrl+C/X copy and cut, Ctrl+Z and
// Ctrl+Shift+Z undo/redo. Home/End and Ctrl+Home/End move within the line and the history.
#endregion

#region Open Questions
// Ctrl+K (delete to end) and Ctrl+Backspace (delete word backward) need additional reader handlers
// before they can be bound.
#endregion

namespace TimeWarp.Nuru;

public sealed class VSCodeKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "VSCode";

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader) =>
    KeyBindingCatalog.Bind(Name, replConsoleReader);

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None)
  ];
}
