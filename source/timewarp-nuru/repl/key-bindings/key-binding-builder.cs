#region Purpose
// Fluent builder that assembles custom key bindings from scratch or from an existing profile.
#endregion

#region Design
// Bindings and exit keys live in two collections: an exit key is a chord whose action runs and then
// ends the read loop (accept line). Remove and Clear drop the exit mark with the binding so the
// two sets cannot disagree; MarkAsExit throws for an unbound chord for the same reason.
// LoadFrom clears first, so starting from a profile replaces any earlier state instead of merging.
// Build copies both collections; later changes to the builder do not reach an already built result.
// Profile actions are bound to a ReplConsoleReader, which is why LoadFrom takes the reader.
// Build returns copies, so later builder changes do not alter an already built result.
// Build's result supports tuple deconstruction into (bindings, exitKeys).
#endregion

namespace TimeWarp.Nuru;

public sealed class KeyBindingBuilder : IKeyBindingBuilder<KeyBindingBuilder>, IBuilder<KeyBindingResult>
{
  private readonly Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> Bindings = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> ExitKeys = [];

  public KeyBindingBuilder Bind(ConsoleKey consoleKey, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    Bindings[(consoleKey, ConsoleModifiers.None)] = action;
    return this;
  }

  public KeyBindingBuilder Bind(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    Bindings[(consoleKey, consoleModifiers)] = action;
    return this;
  }

  public KeyBindingBuilder BindExit(ConsoleKey consoleKey, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKey, ConsoleModifiers.None);
    Bindings[keyBinding] = action;
    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder BindExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKey, consoleModifiers);
    Bindings[keyBinding] = action;
    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder Remove(ConsoleKey consoleKey)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKey, ConsoleModifiers.None);
    Bindings.Remove(keyBinding);
    ExitKeys.Remove(keyBinding);
    return this;
  }

  public KeyBindingBuilder Remove(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKey, consoleModifiers);
    Bindings.Remove(keyBinding);
    ExitKeys.Remove(keyBinding);
    return this;
  }

  public KeyBindingBuilder Clear()
  {
    Bindings.Clear();
    ExitKeys.Clear();
    return this;
  }

  public KeyBindingBuilder LoadFrom(IKeyBindingProfile keyBindingProfile, ReplConsoleReader replConsoleReader)
  {
    ArgumentNullException.ThrowIfNull(keyBindingProfile);
    ArgumentNullException.ThrowIfNull(replConsoleReader);

    Bindings.Clear();
    ExitKeys.Clear();

    foreach (KeyValuePair<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindingKeyValuePair in keyBindingProfile.GetBindings(replConsoleReader))
    {
      Bindings[bindingKeyValuePair.Key] = bindingKeyValuePair.Value;
    }

    foreach ((ConsoleKey Key, ConsoleModifiers Modifiers) exitKey in keyBindingProfile.GetExitKeys())
    {
      ExitKeys.Add(exitKey);
    }

    return this;
  }

  public KeyBindingBuilder MarkAsExit(ConsoleKey consoleKey)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKey, ConsoleModifiers.None);
    if (!Bindings.ContainsKey(keyBinding))
    {
      throw new InvalidOperationException($"Cannot mark unbound key {consoleKey} as exit key. Bind it first.");
    }

    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder MarkAsExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (consoleKey, consoleModifiers);
    if (!Bindings.ContainsKey(keyBinding))
    {
      throw new InvalidOperationException($"Cannot mark unbound key {consoleKey}+{consoleModifiers} as exit key. Bind it first.");
    }

    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder UnmarkAsExit(ConsoleKey consoleKey)
  {
    ExitKeys.Remove((consoleKey, ConsoleModifiers.None));
    return this;
  }

  public KeyBindingBuilder UnmarkAsExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    ExitKeys.Remove((consoleKey, consoleModifiers));
    return this;
  }

  public KeyBindingResult Build() => new()
  {
    Bindings = [with(Bindings)],
    ExitKeys = [.. ExitKeys]
  };

  public int BindingCount => Bindings.Count;

  public int ExitKeyCount => ExitKeys.Count;

  public bool IsBound(ConsoleKey consoleKey) => Bindings.ContainsKey((consoleKey, ConsoleModifiers.None));

  public bool IsBound(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) => Bindings.ContainsKey((consoleKey, consoleModifiers));

  public bool IsExitKey(ConsoleKey consoleKey) => ExitKeys.Contains((consoleKey, ConsoleModifiers.None));

  public bool IsExitKey(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) => ExitKeys.Contains((consoleKey, consoleModifiers));
}
