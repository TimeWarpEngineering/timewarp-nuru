#region Purpose
// Configuration model for the check-version command.
// Deserialized from .timewarp/dev.jsonc under the "checkVersionConfig" key.
// PackageFeedsResolver turns checkVersionConfig.feeds into the feed set both
// publish gates (check-version and `dev release`) read.
#endregion
#region Design
// feeds uses the grammar of packages: comma-separated, entries trimmed, empty
// entries dropped. Names are case-insensitive: "nuget.org" and
// "github-packages". Absent (null) means nuget.org only: the feed set is a
// property of the repo, and a repo that does not publish to GitHub Packages
// must not need a GitHub token to release (see nuget-version-service.cs).
//
// A present value that names no feed ("", ",") or names an unknown feed is a
// configuration error, never a silent fallback to the default. The gates
// report it before any network call. Silently reading nuget.org only for a
// typo such as "github-package" would let a version already on GitHub
// Packages look unpublished.

// Packages is a comma-separated list of NuGet package IDs to check. Resolve returns an error
// string naming the valid feed values, with the feed set None, for any invalid feeds value.
#endregion

namespace DevCli;

internal sealed class CheckVersionConfig
{
  public string? Packages { get; init; }

  public string? Feeds { get; init; }
}

[Flags]
internal enum PackageFeeds
{
  None = 0,

  NuGetOrg = 1,

  GitHubPackages = 2,

  Both = NuGetOrg | GitHubPackages
}

internal readonly record struct PackageFeedsResolution(PackageFeeds ResolvedPackageFeeds, string? Error);

internal static class PackageFeedsResolver
{
  public const string NuGetOrgName = "nuget.org";

  public const string GitHubPackagesName = "github-packages";

  public const PackageFeeds DefaultPackageFeeds = PackageFeeds.NuGetOrg;

  public static PackageFeedsResolution Resolve(string? rawFeeds)
  {
    if (rawFeeds is null)
    {
      return new PackageFeedsResolution(DefaultPackageFeeds, null);
    }

    string[] names = rawFeeds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    if (names.Length == 0)
    {
      return new PackageFeedsResolution(PackageFeeds.None, $"checkVersionConfig.feeds in .timewarp/dev.jsonc names no feed. Valid feeds: {NuGetOrgName}, {GitHubPackagesName} (comma-separated); delete the key for the default ({NuGetOrgName}).");
    }

    PackageFeeds packageFeeds = PackageFeeds.None;
    List<string> unknown = [];

    foreach (string name in names)
    {
      if (string.Equals(name, NuGetOrgName, StringComparison.OrdinalIgnoreCase))
      {
        packageFeeds |= PackageFeeds.NuGetOrg;
      }
      else if (string.Equals(name, GitHubPackagesName, StringComparison.OrdinalIgnoreCase))
      {
        packageFeeds |= PackageFeeds.GitHubPackages;
      }
      else
      {
        unknown.Add(name);
      }
    }

    if (unknown.Count > 0)
    {
      return new PackageFeedsResolution(PackageFeeds.None, $"checkVersionConfig.feeds in .timewarp/dev.jsonc has unknown feed(s): {string.Join(", ", unknown.Select(n => $"'{n}'"))}. Valid feeds: {NuGetOrgName}, {GitHubPackagesName} (comma-separated).");
    }

    return new PackageFeedsResolution(packageFeeds, null);
  }
}
