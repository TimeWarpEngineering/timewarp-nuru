#region Purpose
// Result container returned by KeyBindingBuilder, holding the bindings and exit keys and supporting tuple
// deconstruction.
#endregion

#region Design
// Deconstructs into (bindings, exitKeys), kept for code written against the tuple return.
#endregion

namespace TimeWarp.Nuru;

public sealed class KeyBindingResult
{
  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> Bindings { get; init; } = [];

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> ExitKeys { get; init; } = [];

  public void Deconstruct(
    out Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings,
    out HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys)
  {
    bindings = Bindings;
    exitKeys = ExitKeys;
  }
}
