#region Purpose
// Interface for the fluent key-binding operations shared by standalone and nested builders.
#endregion

#region Design
// One interface keeps the standalone and nested builders from drifting apart: both expose an identical
// surface and the nested one only forwards to the standalone one. TSelf is a self-referential type
// parameter so every call returns the concrete builder and Done() stays reachable on nested chains.
// Bindings are keyed by (ConsoleKey, ConsoleModifiers); binding the same chord again replaces the
// action rather than adding a second one.
// Exit keys end the read loop after their action runs. Unmarking an exit key keeps the binding.
// MarkAsExit requires an existing binding; Remove and Clear also drop exit marks.
#endregion

namespace TimeWarp.Nuru;

public interface IKeyBindingBuilder<TSelf> where TSelf : IKeyBindingBuilder<TSelf>
{
  TSelf Bind(ConsoleKey consoleKey, Func<Task> action);

  TSelf Bind(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, Func<Task> action);

  TSelf BindExit(ConsoleKey consoleKey, Func<Task> action);

  TSelf BindExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, Func<Task> action);

  TSelf Remove(ConsoleKey consoleKey);

  TSelf Remove(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers);

  TSelf Clear();

  TSelf LoadFrom(IKeyBindingProfile keyBindingProfile, ReplConsoleReader replConsoleReader);

  TSelf MarkAsExit(ConsoleKey consoleKey);

  TSelf MarkAsExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers);

  TSelf UnmarkAsExit(ConsoleKey consoleKey);

  TSelf UnmarkAsExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers);

  int BindingCount { get; }

  int ExitKeyCount { get; }

  bool IsBound(ConsoleKey consoleKey);

  bool IsBound(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers);

  bool IsExitKey(ConsoleKey consoleKey);

  bool IsExitKey(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers);
}
