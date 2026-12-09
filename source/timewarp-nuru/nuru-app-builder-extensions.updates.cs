#region Purpose
// Public opt-in for the generated --check-updates route.
#endregion

#region Design
// The method body is a no-op; NuruGenerator recognizes the call and CheckUpdatesEmitter emits the
// handler into the consumer's assembly. That makes this public contract also a promise about the
// emitter: generated code may reference only public TimeWarp.Nuru types (see
// check-updates/check-updates-types.cs).
// AddCheckUpdatesRoute() returns the builder unchanged; the generator interprets the call.
// Generated behavior: query the GitHub releases API, compare the current version with the latest
// release by SemVer, print green when up to date and yellow when an update exists. A stable current
// version compares only with stable releases; a pre-release current version (contains '-') compares
// with every release. Requires RepositoryUrl assembly metadata pointing at a GitHub repository.
#endregion

namespace TimeWarp.Nuru;

public static partial class NuruAppBuilderExtensions
{
  public static TBuilder AddCheckUpdatesRoute<TBuilder>(this TBuilder builder)
    where TBuilder : NuruAppBuilder
  {
    return builder;
  }
}
