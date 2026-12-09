#region Purpose
// Key binding builder nested inside a parent builder (such as REPL options) that returns to it via Done.
#endregion

#region Design
// Composition over duplication: every operation forwards to an inner KeyBindingBuilder, and Done
// builds that result, hands it to the parent through the callback, then returns the parent so the
// outer fluent chain continues. The constructor is internal so only the owning options builder can
// create one with a meaningful callback.
// Done builds the inner result, passes it to the parent callback, and returns the parent so the
// outer chain continues. Typical use is inside ReplOptions key-binding configuration.
#endregion

namespace TimeWarp.Nuru;

public sealed class NestedKeyBindingBuilder<TParent> : IKeyBindingBuilder<NestedKeyBindingBuilder<TParent>>, INestedBuilder<TParent>
  where TParent : class
{
  private readonly KeyBindingBuilder InnerKeyBindingBuilder = new();
  private readonly TParent Parent;
  private readonly Action<KeyBindingResult> OnBuild;

  internal NestedKeyBindingBuilder(TParent parent, Action<KeyBindingResult> onBuild)
  {
    ArgumentNullException.ThrowIfNull(parent);
    ArgumentNullException.ThrowIfNull(onBuild);
    Parent = parent;
    OnBuild = onBuild;
  }

  public NestedKeyBindingBuilder<TParent> Bind(ConsoleKey consoleKey, Func<Task> action)
  {
    InnerKeyBindingBuilder.Bind(consoleKey, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Bind(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, Func<Task> action)
  {
    InnerKeyBindingBuilder.Bind(consoleKey, consoleModifiers, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> BindExit(ConsoleKey consoleKey, Func<Task> action)
  {
    InnerKeyBindingBuilder.BindExit(consoleKey, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> BindExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, Func<Task> action)
  {
    InnerKeyBindingBuilder.BindExit(consoleKey, consoleModifiers, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Remove(ConsoleKey consoleKey)
  {
    InnerKeyBindingBuilder.Remove(consoleKey);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Remove(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    InnerKeyBindingBuilder.Remove(consoleKey, consoleModifiers);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Clear()
  {
    InnerKeyBindingBuilder.Clear();
    return this;
  }

  public NestedKeyBindingBuilder<TParent> LoadFrom(IKeyBindingProfile keyBindingProfile, ReplConsoleReader replConsoleReader)
  {
    InnerKeyBindingBuilder.LoadFrom(keyBindingProfile, replConsoleReader);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> MarkAsExit(ConsoleKey consoleKey)
  {
    InnerKeyBindingBuilder.MarkAsExit(consoleKey);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> MarkAsExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    InnerKeyBindingBuilder.MarkAsExit(consoleKey, consoleModifiers);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> UnmarkAsExit(ConsoleKey consoleKey)
  {
    InnerKeyBindingBuilder.UnmarkAsExit(consoleKey);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> UnmarkAsExit(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    InnerKeyBindingBuilder.UnmarkAsExit(consoleKey, consoleModifiers);
    return this;
  }

  public int BindingCount => InnerKeyBindingBuilder.BindingCount;

  public int ExitKeyCount => InnerKeyBindingBuilder.ExitKeyCount;

  public bool IsBound(ConsoleKey consoleKey) => InnerKeyBindingBuilder.IsBound(consoleKey);

  public bool IsBound(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) => InnerKeyBindingBuilder.IsBound(consoleKey, consoleModifiers);

  public bool IsExitKey(ConsoleKey consoleKey) => InnerKeyBindingBuilder.IsExitKey(consoleKey);

  public bool IsExitKey(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) => InnerKeyBindingBuilder.IsExitKey(consoleKey, consoleModifiers);

  public TParent Done()
  {
    KeyBindingResult keyBindingResult = InnerKeyBindingBuilder.Build();
    OnBuild(keyBindingResult);
    return Parent;
  }
}
