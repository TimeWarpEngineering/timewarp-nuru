#region Purpose
// Public opt-in for the generated --check-updates route.
#endregion

#region Design
// AddCheckUpdatesRoute returns the builder unchanged. The generator recognizes the opt-in and
// emits one call to UpdateChecker.CheckForUpdatesAsync in the consumer's route.
// UpdateChecker will query the GitHub releases API, compare the current version with the latest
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
