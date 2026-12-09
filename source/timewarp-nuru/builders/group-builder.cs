#region Purpose
// Fluent builder for nested route groups that share a prefix, e.g. `admin config get {key}`.
#endregion

#region Design
// Map and WithGroupPrefix are no-op stubs. NuruGenerator accumulates the prefixes of enclosing
// groups at compile time and applies them to each route pattern, so no grouping exists at
// runtime. Prefixes must therefore be compile-time strings.
// TParent is the type Done() returns to: WithGroupPrefix returns GroupBuilder<GroupBuilder<TParent>>
// so each Done() unwinds exactly one nesting level.
// The constructor is internal; groups are only created through WithGroupPrefix.
// A nested group's prefix is combined with its enclosing group's prefix ("admin" then "config"
// yields "admin config"), and each route's pattern is appended: "admin config get {key}".
#endregion

namespace TimeWarp.Nuru;

public sealed class GroupBuilder<TParent> : INestedBuilder<TParent>
  where TParent : class
{
  private readonly TParent ParentBuilder;

  internal GroupBuilder(TParent parent)
  {
    ParentBuilder = parent;
  }

  public TParent Done() => ParentBuilder;

  public GroupEndpointBuilder<TParent> Map(string pattern)
  {
    _ = pattern;
    return new GroupEndpointBuilder<TParent>(this);
  }

  public GroupBuilder<GroupBuilder<TParent>> WithGroupPrefix(string prefix)
  {
    _ = prefix;
    return new GroupBuilder<GroupBuilder<TParent>>(this);
  }
}
