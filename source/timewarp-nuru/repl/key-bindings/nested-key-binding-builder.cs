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
  private readonly KeyBindingBuilder Inner = new();
  private readonly TParent Parent;
  private readonly Action<KeyBindingResult> OnBuild;

  internal NestedKeyBindingBuilder(TParent parent, Action<KeyBindingResult> onBuild)
  {
    ArgumentNullException.ThrowIfNull(parent);
    ArgumentNullException.ThrowIfNull(onBuild);
    Parent = parent;
    OnBuild = onBuild;
  }

  public NestedKeyBindingBuilder<TParent> Bind(ConsoleKey key, Func<Task> action)
  {
    Inner.Bind(key, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Bind(ConsoleKey key, ConsoleModifiers modifiers, Func<Task> action)
  {
    Inner.Bind(key, modifiers, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> BindExit(ConsoleKey key, Func<Task> action)
  {
    Inner.BindExit(key, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> BindExit(ConsoleKey key, ConsoleModifiers modifiers, Func<Task> action)
  {
    Inner.BindExit(key, modifiers, action);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Remove(ConsoleKey key)
  {
    Inner.Remove(key);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Remove(ConsoleKey key, ConsoleModifiers modifiers)
  {
    Inner.Remove(key, modifiers);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> Clear()
  {
    Inner.Clear();
    return this;
  }

  public NestedKeyBindingBuilder<TParent> LoadFrom(IKeyBindingProfile profile, ReplConsoleReader reader)
  {
    Inner.LoadFrom(profile, reader);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> MarkAsExit(ConsoleKey key)
  {
    Inner.MarkAsExit(key);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> MarkAsExit(ConsoleKey key, ConsoleModifiers modifiers)
  {
    Inner.MarkAsExit(key, modifiers);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> UnmarkAsExit(ConsoleKey key)
  {
    Inner.UnmarkAsExit(key);
    return this;
  }

  public NestedKeyBindingBuilder<TParent> UnmarkAsExit(ConsoleKey key, ConsoleModifiers modifiers)
  {
    Inner.UnmarkAsExit(key, modifiers);
    return this;
  }

  public int BindingCount => Inner.BindingCount;

  public int ExitKeyCount => Inner.ExitKeyCount;

  public bool IsBound(ConsoleKey key) => Inner.IsBound(key);

  public bool IsBound(ConsoleKey key, ConsoleModifiers modifiers) => Inner.IsBound(key, modifiers);

  public bool IsExitKey(ConsoleKey key) => Inner.IsExitKey(key);

  public bool IsExitKey(ConsoleKey key, ConsoleModifiers modifiers) => Inner.IsExitKey(key, modifiers);

  public TParent Done()
  {
    KeyBindingResult result = Inner.Build();
    OnBuild(result);
    return Parent;
  }
}
