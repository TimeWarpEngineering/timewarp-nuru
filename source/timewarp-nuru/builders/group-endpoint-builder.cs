#region Purpose
// Endpoint builder for routes declared inside a group; Done() returns to the parent GroupBuilder.
#endregion

#region Design
// Mirrors EndpointBuilder's compile-time-only stubs (NuruGenerator reads each call; none execute
// logic) but returns to the owning GroupBuilder from Done(). Group routes inherit the group prefix
// at compile time, not through this type.
// It exposes a narrower surface than EndpointBuilder: no Implements, Map or Build, and no implicit
// conversion, so a group chain must be closed with Done() before continuing.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): DispatchImplements accepts any route builder, but this type has no
//     Implements<TFilter> method, so [filter] interfaces cannot be attached to a grouped fluent
//     route. Is that omission intentional (use endpoint classes instead), or a gap?
#endregion

namespace TimeWarp.Nuru;

public sealed class GroupEndpointBuilder<TGroupParent> : INestedBuilder<GroupBuilder<TGroupParent>>
  where TGroupParent : class
{
  private readonly GroupBuilder<TGroupParent> ParentGroupBuilder;

  internal GroupEndpointBuilder(GroupBuilder<TGroupParent> parentGroupBuilder)
  {
    ParentGroupBuilder = parentGroupBuilder;
  }

  public GroupBuilder<TGroupParent> Done() => ParentGroupBuilder;

  public GroupEndpointBuilder<TGroupParent> WithHandler(Delegate handlerDelegate)
  {
    _ = handlerDelegate;
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> WithDescription(string description)
  {
    _ = description;
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> WithExample(string command, string? description = null)
  {
    _ = command;
    _ = description;
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> AsQuery()
  {
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> AsCommand()
  {
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> AsIdempotentCommand()
  {
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> LocalOnly()
  {
    return this;
  }

  public GroupEndpointBuilder<TGroupParent> Exclusive()
  {
    return this;
  }
}
