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
  TSelf Bind(ConsoleKey key, Func<Task> action);

  TSelf Bind(ConsoleKey key, ConsoleModifiers modifiers, Func<Task> action);

  TSelf BindExit(ConsoleKey key, Func<Task> action);

  TSelf BindExit(ConsoleKey key, ConsoleModifiers modifiers, Func<Task> action);

  TSelf Remove(ConsoleKey key);

  TSelf Remove(ConsoleKey key, ConsoleModifiers modifiers);

  TSelf Clear();

  TSelf LoadFrom(IKeyBindingProfile profile, ReplConsoleReader reader);

  TSelf MarkAsExit(ConsoleKey key);

  TSelf MarkAsExit(ConsoleKey key, ConsoleModifiers modifiers);

  TSelf UnmarkAsExit(ConsoleKey key);

  TSelf UnmarkAsExit(ConsoleKey key, ConsoleModifiers modifiers);

  int BindingCount { get; }

  int ExitKeyCount { get; }

  bool IsBound(ConsoleKey key);

  bool IsBound(ConsoleKey key, ConsoleModifiers modifiers);

  bool IsExitKey(ConsoleKey key);

  bool IsExitKey(ConsoleKey key, ConsoleModifiers modifiers);
}
