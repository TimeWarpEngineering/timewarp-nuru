#region Purpose
// Contract a REPL editing style (Default, Emacs, Vi, VSCode) implements to supply its key bindings and
// exit keys.
#endregion

#region Design
// Bindings are returned from GetBindings(reader) rather than stored, because the handlers are instance
// methods of the ReplConsoleReader that consumes them; each reader gets its own delegates. Exit keys
// are separate from bindings: the reader runs a chord's action first, then returns the input line
// if the chord is an exit key. Profiles are instantiable by name only through the internal factory
// (Default, Emacs, Vi, VSCode); custom profiles are passed as instances.
// Typical exit keys are Enter (submit) and Ctrl+D (EOF) in profiles that use them.
#endregion

namespace TimeWarp.Nuru;

public interface IKeyBindingProfile
{
  string Name { get; }

  Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader);

  HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys();
}
