#region Purpose
// Attribute that declares an option on a route-group base class, inherited by every route in the group.
#endregion

#region Design
// Read by the endpoint extractor, which walks the whole base-class chain of a request class and
// adds each [GroupOption] property to the route as an option, so a group's shared options are
// declared once on the [NuruRouteGroup] base. A leading dash on either form is trimmed. Kept
// separate from [Option] so an option belonging to the group is distinguishable from one
// belonging to a single route.
// Works like [Option] (LongForm required, ShortForm optional, Description for help) but is declared
// once on the group base class and shared by every request that inherits it. Do not include dashes in
// the attribute; the generator adds them.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class GroupOptionAttribute : Attribute
{
  public string LongForm { get; }

  public string? ShortForm { get; }

  public string? Description { get; set; }

  public GroupOptionAttribute(string longForm, string? shortForm = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(longForm);
    LongForm = longForm;
    ShortForm = shortForm;
  }
}
