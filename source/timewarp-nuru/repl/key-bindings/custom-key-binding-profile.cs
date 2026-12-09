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
  private readonly IKeyBindingProfile? BaseKeyBindingProfile;
  private readonly List<BindingModification> Modifications = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> RemovedBindings = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> AddedExitKeys = [];
  private readonly HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> RemovedExitKeys = [];
  private string ProfileName = "Custom";

  public CustomKeyBindingProfile()
  {
    BaseKeyBindingProfile = null;
  }

  public CustomKeyBindingProfile(IKeyBindingProfile baseKeyBindingProfile)
  {
    ArgumentNullException.ThrowIfNull(baseKeyBindingProfile);
    BaseKeyBindingProfile = baseKeyBindingProfile;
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
    ConsoleKey consoleKey,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    RemovedBindings.Remove((consoleKey, ConsoleModifiers.None));
    Modifications.Add(new BindingModification(consoleKey, ConsoleModifiers.None, actionFactory));
    return this;
  }

  public CustomKeyBindingProfile Override
  (
    ConsoleKey consoleKey,
    ConsoleModifiers consoleModifiers,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    RemovedBindings.Remove((consoleKey, consoleModifiers));
    Modifications.Add(new BindingModification(consoleKey, consoleModifiers, actionFactory));
    return this;
  }

  public CustomKeyBindingProfile Add
  (
    ConsoleKey consoleKey,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  ) => Override(consoleKey, actionFactory);

  public CustomKeyBindingProfile Add
  (
    ConsoleKey consoleKey,
    ConsoleModifiers consoleModifiers,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  ) => Override(consoleKey, consoleModifiers, actionFactory);

  public CustomKeyBindingProfile Remove(ConsoleKey consoleKey)
  {
    RemovedBindings.Add((consoleKey, ConsoleModifiers.None));
    RemovedExitKeys.Add((consoleKey, ConsoleModifiers.None));
    return this;
  }

  public CustomKeyBindingProfile Remove(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    RemovedBindings.Add((consoleKey, consoleModifiers));
    RemovedExitKeys.Add((consoleKey, consoleModifiers));
    return this;
  }

  public CustomKeyBindingProfile AddExitKey
  (
    ConsoleKey consoleKey,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    (ConsoleKey, ConsoleModifiers) keyBinding = (consoleKey, ConsoleModifiers.None);
    RemovedBindings.Remove(keyBinding);
    RemovedExitKeys.Remove(keyBinding);
    Modifications.Add(new BindingModification(consoleKey, ConsoleModifiers.None, actionFactory));
    AddedExitKeys.Add(keyBinding);
    return this;
  }

  public CustomKeyBindingProfile AddExitKey
  (
    ConsoleKey consoleKey,
    ConsoleModifiers consoleModifiers,
    Func<ReplConsoleReader, Func<Task>> actionFactory
  )
  {
    ArgumentNullException.ThrowIfNull(actionFactory);
    (ConsoleKey, ConsoleModifiers) keyBinding = (consoleKey, consoleModifiers);
    RemovedBindings.Remove(keyBinding);
    RemovedExitKeys.Remove(keyBinding);
    Modifications.Add(new BindingModification(consoleKey, consoleModifiers, actionFactory));
    AddedExitKeys.Add(keyBinding);
    return this;
  }

  public CustomKeyBindingProfile MarkExitKey(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    (ConsoleKey, ConsoleModifiers) keyBinding = (consoleKey, consoleModifiers);
    RemovedExitKeys.Remove(keyBinding);
    AddedExitKeys.Add(keyBinding);
    return this;
  }

  public CustomKeyBindingProfile RemoveExitKey(ConsoleKey consoleKey)
  {
    RemovedExitKeys.Add((consoleKey, ConsoleModifiers.None));
    AddedExitKeys.Remove((consoleKey, ConsoleModifiers.None));
    return this;
  }

  public CustomKeyBindingProfile RemoveExitKey(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    RemovedExitKeys.Add((consoleKey, consoleModifiers));
    AddedExitKeys.Remove((consoleKey, consoleModifiers));
    return this;
  }

  public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader)
  {
    ArgumentNullException.ThrowIfNull(replConsoleReader);

    Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings = BaseKeyBindingProfile is not null
      ? [with(BaseKeyBindingProfile.GetBindings(replConsoleReader))]
      : [];

    foreach ((ConsoleKey Key, ConsoleModifiers Modifiers) key in RemovedBindings)
    {
      bindings.Remove(key);
    }

    foreach (BindingModification bindingModification in Modifications)
    {
      (ConsoleKey, ConsoleModifiers) key = (bindingModification.ConsoleKey, bindingModification.ConsoleModifiers);
      if (!RemovedBindings.Contains(key))
      {
        bindings[key] = bindingModification.ActionFactory(replConsoleReader);
      }
    }

    return bindings;
  }

  public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys()
  {
    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys = BaseKeyBindingProfile is not null
      ? [.. BaseKeyBindingProfile.GetExitKeys()]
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
    ConsoleKey ConsoleKey,
    ConsoleModifiers ConsoleModifiers,
    Func<ReplConsoleReader, Func<Task>> ActionFactory
  );
}
