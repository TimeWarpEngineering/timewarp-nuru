#region Purpose
// Check fresh builds and green-key downloads against the packages this tree should produce.
#endregion

#region Design
// Derive the expected set independently of the ordered build list so an omitted project
// fails before upload. Use the same filename comparison as release promotion.
#endregion

namespace DevCli;

internal static class PackageSetCheck
{
  internal static async Task<string?> FindMismatchAsync
  (
    string repoRoot,
    IPackableProjectService packableProjectService,
    CancellationToken cancellationToken
  )
  {
    IReadOnlyList<PackableProject> projects = await packableProjectService
      .GetPackableProjectsAsync(repoRoot, cancellationToken)
      .ConfigureAwait(false);
    string? version = PropsVersionReader.Read(repoRoot);
    if (projects.Count == 0 || string.IsNullOrWhiteSpace(version))
    {
      return "derived=unreadable";
    }

    string directory = Path.Combine(repoRoot, "artifacts", "packages");
    string[] files = Directory.Exists(directory) ? Directory.GetFiles(directory, "*.nupkg") : [];
    IReadOnlyList<string> names = [.. files.Select(Path.GetFileName).OfType<string>()];
    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(names, projects, version);
    if (packageSetVerification.IsMatch)
    {
      return null;
    }

    return "missing=" + string.Join(",", packageSetVerification.Missing) + " unexpected=" + string.Join(",", packageSetVerification.Unexpected);
  }
}
