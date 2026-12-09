#region Purpose
// Customizable key binding profile that extends an existing profile or starts from scratch.
#endregion

#region Design
// A decorator over an optional base profile: edits are recorded and replayed in GetBindings and
// GetExitKeys, so the base is never mutated and the same custom profile can wrap any base.
// Order matters between Remove and Override/Add for the same chord: the most recent call wins,
// because each clears the other's record. Remove also drops the exit mark; AddExitKey also binds.
// Overrides take action factories (ReplConsoleReader -> handler) because handlers need a reader.
// WithName exists on this type as well as on the app builder; the generator's semantic check keeps
// it from dispatching this one as a DSL call.
// Exit keys make ReadLine return to the caller after the bound action runs. MarkAsExit does not
// create a binding: the chord still needs one from the base profile or an Override.
// Remove deletes the binding from both the base and earlier modifications, and drops its exit mark.
// Add/Override are aliases: an existing binding for the chord is replaced, including a removed one.
#endregion

namespace TimeWarp.Nuru;

public sealed class CustomKeyBindingProfile : IKeyBindingProfile
{
  private readonly IKeyBindingProfile? BaseProfile;
  private readonly List<BindingModification> Modifications = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> RemovedBindings = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> AddedExitKeys = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> RemovedExitKeys = [];
  private string ProfileName = "Custom";

  public CustomKeyBindingProfile()
  {
    BaseProfile = null;
  }

  public CustomKeyBindingProfile(IKeyBindingProfile baseProfile)
  {
    ArgumentNullException.ThrowIfNull(baseProfile);
    BaseProfile = baseProfile;
  }

  public string Name => ProfileName;

  public CustomKeyBindingProfile WithName(string name)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ProfileName = name;
    return this;
  }

  public CustomKeyBindingProfile Override
  (
    ConsoleKey key,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    RemovedBindings.Remove((key, ConsoleModifiers.None));
    Modifications.Add(new BindingModification(key, ConsoleModifiers.None, actionFactory));
    return this;
  }

  public CustomKeyBindingProfile Override
  (
    ConsoleKey key,
    ConsoleModifiers modifiers,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    RemovedBindings.Remove((key, modifiers));
    Modifications.Add(new BindingModification(key, modifiers, actionFactory));
    return this;
  }

  public CustomKeyBindingProfile Add
  (
    ConsoleKey key,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  ) => Override(key, actionFactory);

  public CustomKeyBindingProfile Add
  (
    ConsoleKey key,
    ConsoleModifiers modifiers,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  ) => Override(key, modifiers, actionFactory);

  public CustomKeyBindingProfile Remove(ConsoleKey key)
  {
    RemovedBindings.Add((key, ConsoleModifiers.None));
    RemovedExitKeys.Add((key, ConsoleModifiers.None));
    return this;
  }

  public CustomKeyBindingProfile Remove(ConsoleKey key, ConsoleModifiers modifiers)
  {
    RemovedBindings.Add((key, modifiers));
    RemovedExitKeys.Add((key, modifiers));
    return this;
  }

  public CustomKeyBindingProfile AddExitKey
  (
    ConsoleKey key,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    (ConsoleKey, ConsoleModifiers) keyBinding = (key, ConsoleModifiers.None);
    RemovedBindings.Remove(keyBinding);
    RemovedExitKeys.Remove(keyBinding);
    Modifications.Add(new BindingModification(key, ConsoleModifiers.None, actionFactory));
    AddedExitKeys.Add(keyBinding);
    return this;
  }

  public CustomKeyBindingProfile AddExitKey
  (
    ConsoleKey key,
    ConsoleModifiers modifiers,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    (ConsoleKey, ConsoleModifiers) keyBinding = (key, modifiers);
    RemovedBindings.Remove(keyBinding);
    RemovedExitKeys.Remove(keyBinding);
    Modifications.Add(new BindingModification(key, modifiers, actionFactory));
    AddedExitKeys.Add(keyBinding);
    return this;
  }

  public CustomKeyBindingProfile MarkExitKey(ConsoleKey key, ConsoleModifiers modifiers)
  {
    (ConsoleKey, ConsoleModifiers) keyBinding = (key, modifiers);
    RemovedExitKeys.Remove(keyBinding);
    AddedExitKeys.Add(keyBinding);
    return this;
  }

  public CustomKeyBindingProfile RemoveExitKey(ConsoleKey key)
  {
    RemovedExitKeys.Add((key, ConsoleModifiers.None));
    AddedExitKeys.Remove((key, ConsoleModifiers.None));
    return this;
  }

  public CustomKeyBindingProfile RemoveExitKey(ConsoleKey key, ConsoleModifiers modifiers)
  {
    RemovedExitKeys.Add((key, modifiers));
    AddedExitKeys.Remove((key, modifiers));
    return this;
  }

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader reader)
  {
    ArgumentNullException.ThrowIfNull(reader);

    Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings = BaseProfile is not null
      ? [with(BaseProfile.GetBindings(reader))]
      : [];

    foreach ((ConsoleKey Key, ConsoleModifiers Modifiers) key in RemovedBindings)
    {
      bindings.Remove(key);
    }

    foreach (BindingModification modification in Modifications)
    {
      (ConsoleKey, ConsoleModifiers) key = (modification.Key, modification.Modifiers);
      if (!RemovedBindings.Contains(key))
      {
        bindings[key] = modification.ActionFactory(reader);
      }
    }

    return bindings;
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys()
  {
    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys = BaseProfile is not null
      ? [.. BaseProfile.GetExitKeys()]
      : [];

    foreach ((ConsoleKey Key, ConsoleModifiers Modifiers) key in RemovedExitKeys)
    {
      exitKeys.Remove(key);
    }

    foreach ((ConsoleKey Key, ConsoleModifiers Modifiers) key in AddedExitKeys)
    {
      exitKeys.Add(key);
    }

    return exitKeys;
  }

  private sealed record BindingModification
  (
    ConsoleKey Key,
    ConsoleModifiers Modifiers,
    Func<ReplConsoleReader, Func<Task>> ActionFactory
  );
}
