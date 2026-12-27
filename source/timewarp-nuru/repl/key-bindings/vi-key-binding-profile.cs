#region Purpose
// Vi-inspired key binding profile that stays in insert mode, with Vi-style navigation keys.
#endregion

#region Design
// Insert-mode only: the profile has no modal state, so Escape clears the line instead of switching
// to a command mode. Ctrl+D is not an exit key; it deletes a character or signals EOF through the
// reader's exit flag, and Enter is the only accept-line chord.
// Not a full Vi modal editor: no normal/visual mode switching. ConsoleKey cannot distinguish
// Ctrl+[ from Escape, so only Escape is bound.
#endregion

#region Open Questions
// Full modal editing: Escape could switch to a normal mode with h/l (left/right), w/b (word),
// 0/$ (line start/end), k/j (history), and i (insert mode).
#endregion

namespace TimeWarp.Nuru;

public sealed class ViKeyBindingProfile : IKeyBindingProfile
{
  public string Name => "Vi";

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader) =>
    KeyBindingCatalog.Bind(Name, replConsoleReader);

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() =>
  [
    (ConsoleKey.Enter, ConsoleModifiers.None),
  ];
}
