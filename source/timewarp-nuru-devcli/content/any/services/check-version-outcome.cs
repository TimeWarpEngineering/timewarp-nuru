#region Purpose
// Resolve the package set once and classify its version across all declared feeds.
#endregion
#region Design
// Lookup and input failures carry both the operator diagnostic and the job abort reason.
// Compare the maximum before deciding whether a partial push or symbol retry is possible.
// Distance is advisory and cannot compare versions with different cores or labels.
#endregion

namespace DevCli;

internal enum CheckVersionOutcome
{
  NewVersion,
  PartiallyPublished,
  AlreadyReleased,
  LookupFailed,
  NoPackages,
  Behind
}

internal sealed record CheckVersionResult
(
  CheckVersionOutcome CheckVersionOutcome,
  string? Version,
  string? Latest,
  IReadOnlyList<string> Packages,
  IReadOnlyList<string> Published,
  string? Error = null,
  string? AbortReason = null
)
{
  public static CheckVersionResult Failed(string error, string reason = "check-version failed (see the error above)") =>
    new(CheckVersionOutcome.LookupFailed, null, null, [], [], Error: error, AbortReason: reason);
}

internal sealed class CheckVersionService(NuGetVersionService nuGetVersionService, IPackableProjectService packableProjectService)
{
  public async Task<CheckVersionResult> CheckAsync
  (
    string? repoRoot,
    string? version,
    string? packageInput,
    PackageFeedsResolution packageFeedsResolution,
    CancellationToken cancellationToken
  )
  {
    if (packageFeedsResolution.Error is not null)
    {
      return CheckVersionResult.Failed(packageFeedsResolution.Error);
    }

    IReadOnlyList<string> packages;

    if (packageInput is not null)
    {
      packages = PublishStateClassifier.ParsePackageList(packageInput);
    }
    else if (repoRoot is not null)
    {
      IReadOnlyList<PackableProject> packableProjects = await packableProjectService
        .GetPackableProjectsAsync(repoRoot, cancellationToken)
        .ConfigureAwait(false);

      packages = [.. packableProjects.Select(packableProject => packableProject.PackageId)];
    }
    else
    {
      packages = [];
    }

    if (packages.Count == 0)
    {
      return new(CheckVersionOutcome.NoPackages, null, null, [], [],
        Error: "no packable projects found under source/ and no packages configured. Use checkVersionConfig.packages in dev.jsonc.",
        AbortReason: "no packable projects found");
    }

    List<string> invalidPackages = [.. packages.Where(p => !NuGetVersionService.IsValidPackageId(p))];
    if (invalidPackages.Count > 0)
    {
      return CheckVersionResult.Failed($"invalid NuGet package id(s): {string.Join(", ", invalidPackages)}");
    }

    if (version is null)
    {
      return CheckVersionResult.Failed("could not read Version from source/Directory.Build.props");
    }

    List<string> alreadyPublished = [];
    string? latestNuGetVersion = null;

    foreach (string pkg in packages)
    {
      PackageFeedLookup packageFeedLookup;
      try
      {
        packageFeedLookup = await nuGetVersionService
          .LookupAsync(pkg, packageFeedsResolution.ResolvedPackageFeeds, cancellationToken)
          .ConfigureAwait(false);
      }
      catch (HttpRequestException httpRequestException)
      {
        return CheckVersionResult.Failed(
          $"NuGet lookup for '{pkg}' failed: {httpRequestException.Message}\n  Cannot determine whether this version is already published; refusing to report it as safe to release. Retry when NuGet is reachable.",
          "nuget.org lookup failed — retry when nuget.org is reachable");
      }

      PackagePublishVerdict packagePublishVerdict = packageFeedLookup.Check(version);
      if (packagePublishVerdict == PackagePublishVerdict.Unknown)
      {
        return CheckVersionResult.Failed(
          string.Join("\n", packageFeedLookup.FormatUnknownRefusal(version)),
          $"GitHub Packages feed {NuGetVersionService.GitHubPackagesServiceIndexUrl} unreadable ({packageFeedLookup.GitHubPackageFeedUnreadableException?.StatusDisplay ?? "no HTTP response"}) — add 'packages: read' to the job permissions");
      }

      string? highestVersion = packageFeedLookup.LatestVersion;

      if (highestVersion is not null &&
          (latestNuGetVersion is null || NuGetVersionService.CompareVersions(highestVersion, latestNuGetVersion) > 0))
      {
        latestNuGetVersion = highestVersion;
      }

      if (packagePublishVerdict == PackagePublishVerdict.Published)
      {
        alreadyPublished.Add(pkg);
      }
    }

    if (latestNuGetVersion is not null && NuGetVersionService.CompareVersions(version, latestNuGetVersion) < 0)
    {
      string reason = $"Version {version} is behind the latest version {latestNuGetVersion}.";
      return new(CheckVersionOutcome.Behind, version, latestNuGetVersion, packages, alreadyPublished, Error: reason, AbortReason: reason);
    }

    CheckVersionOutcome checkVersionOutcome = PublishStateClassifier.Classify(packages.Count, alreadyPublished.Count) switch
    {
      PublishState.None => CheckVersionOutcome.NewVersion,
      PublishState.Partial => CheckVersionOutcome.PartiallyPublished,
      PublishState.All => CheckVersionOutcome.AlreadyReleased,
      _ => throw new InvalidOperationException("Unknown publish state.")
    };

    return new(checkVersionOutcome, version, latestNuGetVersion, packages, alreadyPublished,
      AbortReason: checkVersionOutcome == CheckVersionOutcome.AlreadyReleased ? "version already released" : null);
  }
}
