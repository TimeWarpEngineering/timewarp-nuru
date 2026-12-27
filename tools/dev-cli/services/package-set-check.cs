#region Purpose
// Check fresh builds and green-key downloads against the packages this tree should produce.
#endregion

#region Design
// Derive the expected set independently of the ordered build list so an omitted project
// fails before upload. Use the same filename comparison as release promotion.
// Clear prior outputs only for builds. A matching leftover can hide an omitted project,
// and a stale version can fail a valid build.
#endregion

namespace DevCli;

internal static class PackageSetCheck
{
  private static string[] GetPackageFiles(string repoRoot)
  {
    string directory = Path.Combine(repoRoot, "artifacts", "packages");
    return Directory.Exists(directory) ? Directory.GetFiles(directory, "*.nupkg") : [];
  }

  internal static void ClearPreviousPackages(string repoRoot)
  {
    foreach (string file in GetPackageFiles(repoRoot))
    {
      File.Delete(file);
    }
  }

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

    IReadOnlyList<string> names = [.. GetPackageFiles(repoRoot).Select(Path.GetFileName).OfType<string>()];
    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(names, projects, version);
    if (packageSetVerification.IsMatch)
    {
      return null;
    }

    return "missing=" + string.Join(",", packageSetVerification.Missing) + " unexpected=" + string.Join(",", packageSetVerification.Unexpected);
  }
}
