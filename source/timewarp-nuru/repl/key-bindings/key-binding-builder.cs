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

  public KeyBindingBuilder Bind(ConsoleKey key, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    Bindings[(key, ConsoleModifiers.None)] = action;
    return this;
  }

  public KeyBindingBuilder Bind(ConsoleKey key, ConsoleModifiers modifiers, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    Bindings[(key, modifiers)] = action;
    return this;
  }

  public KeyBindingBuilder BindExit(ConsoleKey key, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (key, ConsoleModifiers.None);
    Bindings[keyBinding] = action;
    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder BindExit(ConsoleKey key, ConsoleModifiers modifiers, Func<Task> action)
  {
    ArgumentNullException.ThrowIfNull(action);
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (key, modifiers);
    Bindings[keyBinding] = action;
    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder Remove(ConsoleKey key)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (key, ConsoleModifiers.None);
    Bindings.Remove(keyBinding);
    ExitKeys.Remove(keyBinding);
    return this;
  }

  public KeyBindingBuilder Remove(ConsoleKey key, ConsoleModifiers modifiers)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (key, modifiers);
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

  public KeyBindingBuilder LoadFrom(IKeyBindingProfile profile, ReplConsoleReader reader)
  {
    ArgumentNullException.ThrowIfNull(profile);
    ArgumentNullException.ThrowIfNull(reader);

    Bindings.Clear();
    ExitKeys.Clear();

    foreach (KeyValuePair<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> binding in profile.GetBindings(reader))
    {
      Bindings[binding.Key] = binding.Value;
    }

    foreach ((ConsoleKey Key, ConsoleModifiers Modifiers) exitKey in profile.GetExitKeys())
    {
      ExitKeys.Add(exitKey);
    }

    return this;
  }

  public KeyBindingBuilder MarkAsExit(ConsoleKey key)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (key, ConsoleModifiers.None);
    if (!Bindings.ContainsKey(keyBinding))
    {
      throw new InvalidOperationException($"Cannot mark unbound key {key} as exit key. Bind it first.");
    }

    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder MarkAsExit(ConsoleKey key, ConsoleModifiers modifiers)
  {
    (ConsoleKey Key, ConsoleModifiers Modifiers) keyBinding = (key, modifiers);
    if (!Bindings.ContainsKey(keyBinding))
    {
      throw new InvalidOperationException($"Cannot mark unbound key {key}+{modifiers} as exit key. Bind it first.");
    }

    ExitKeys.Add(keyBinding);
    return this;
  }

  public KeyBindingBuilder UnmarkAsExit(ConsoleKey key)
  {
    ExitKeys.Remove((key, ConsoleModifiers.None));
    return this;
  }

  public KeyBindingBuilder UnmarkAsExit(ConsoleKey key, ConsoleModifiers modifiers)
  {
    ExitKeys.Remove((key, modifiers));
    return this;
  }

  public KeyBindingResult Build() => new()
  {
    Bindings = [with(Bindings)],
    ExitKeys = [.. ExitKeys]
  };

  public int BindingCount => Bindings.Count;

  public int ExitKeyCount => ExitKeys.Count;

  public bool IsBound(ConsoleKey key) => Bindings.ContainsKey((key, ConsoleModifiers.None));

  public bool IsBound(ConsoleKey key, ConsoleModifiers modifiers) => Bindings.ContainsKey((key, modifiers));

  public bool IsExitKey(ConsoleKey key) => ExitKeys.Contains((key, ConsoleModifiers.None));

  public bool IsExitKey(ConsoleKey key, ConsoleModifiers modifiers) => ExitKeys.Contains((key, modifiers));
}
