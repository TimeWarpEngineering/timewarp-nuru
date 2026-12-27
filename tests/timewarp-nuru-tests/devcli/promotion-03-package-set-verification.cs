#!/usr/bin/env -S dotnet --

#region Purpose
// Check build output cleanup and the package comparison shared with downloaded artifacts.
#endregion

#region Design
// - The expected name per project is exactly "{PackageId}.{version}.nupkg" (Ordinal), mirroring the release push
//   step's cross-check but against a downloaded CI artifact instead of fresh `dotnet pack` output.
// - Unexpected catches any other .nupkg regardless of version, including the same PackageId at a stale version, which
//   is how a CI run that predates a version bump is caught: it appears as both missing and unexpected.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class PackageSetVerificationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PackageSetVerificationTests>();

  private const string Version = "3.0.0-beta.72";

  private static readonly IReadOnlyList<PackableProject> FiveProjects =
  [
    new PackableProject("source/a/a.csproj", "TimeWarp.Nuru"),
    new PackableProject("source/b/b.csproj", "TimeWarp.Nuru.Analyzers"),
    new PackableProject("source/c/c.csproj", "TimeWarp.Nuru.Core"),
    new PackableProject("source/d/d.csproj", "TimeWarp.Nuru.DevCli"),
    new PackableProject("source/e/e.csproj", "TimeWarp.Nuru.Search")
  ];

  private static IReadOnlyList<string> ExpectedFileNamesFor(IReadOnlyList<PackableProject> projects, string version) =>
    [.. projects.Select(packableProject => $"{packableProject.PackageId}.{version}.nupkg")];

  public static async Task Build_clears_old_and_matching_packages_but_keeps_other_files()
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("package-set-");
    try
    {
      string repoRoot = repoDirectoryInfo.FullName;
      PackageSetCheck.ClearPreviousPackages(repoRoot);

      string packages = Path.Combine(repoRoot, "artifacts", "packages");
      Directory.CreateDirectory(packages);
      string oldPackage = Path.Combine(packages, "TimeWarp.Nuru.3.0.0-beta.71.nupkg");
      string matchingPackage = Path.Combine(packages, $"TimeWarp.Nuru.{Version}.nupkg");
      string otherFile = Path.Combine(packages, "notes.txt");
      await File.WriteAllTextAsync(oldPackage, "old");
      await File.WriteAllTextAsync(matchingPackage, "matching");
      await File.WriteAllTextAsync(otherFile, "keep");

      PackageSetCheck.ClearPreviousPackages(repoRoot);

      File.Exists(oldPackage).ShouldBeFalse();
      File.Exists(matchingPackage).ShouldBeFalse();
      File.Exists(otherFile).ShouldBeTrue();
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Exact_match_of_all_five_packages_is_a_match()
  {
    IReadOnlyList<string> actual = ExpectedFileNamesFor(FiveProjects, Version);

    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actual, FiveProjects, Version);

    packageSetVerification.IsMatch.ShouldBeTrue();
    packageSetVerification.Missing.ShouldBeEmpty();
    packageSetVerification.Unexpected.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task One_missing_package_is_reported()
  {
    List<string> actual = [.. ExpectedFileNamesFor(FiveProjects, Version)];
    actual.RemoveAt(2);

    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actual, FiveProjects, Version);

    packageSetVerification.IsMatch.ShouldBeFalse();
    packageSetVerification.Missing.ShouldBe(["TimeWarp.Nuru.Core.3.0.0-beta.72.nupkg"]);
    packageSetVerification.Unexpected.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task Extra_package_at_the_expected_version_is_unexpected()
  {
    List<string> actual = [.. ExpectedFileNamesFor(FiveProjects, Version), "TimeWarp.Nuru.Extra.3.0.0-beta.72.nupkg"];

    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actual, FiveProjects, Version);

    packageSetVerification.IsMatch.ShouldBeFalse();
    packageSetVerification.Missing.ShouldBeEmpty();
    packageSetVerification.Unexpected.ShouldBe(["TimeWarp.Nuru.Extra.3.0.0-beta.72.nupkg"]);

    await Task.CompletedTask;
  }

  public static async Task Same_package_at_a_different_version_is_unexpected_not_a_substitute_match()
  {
    List<string> actual = [.. ExpectedFileNamesFor(FiveProjects, Version)];
    actual[0] = "TimeWarp.Nuru.3.0.0-beta.71.nupkg";

    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actual, FiveProjects, Version);

    packageSetVerification.IsMatch.ShouldBeFalse();
    packageSetVerification.Missing.ShouldBe(["TimeWarp.Nuru.3.0.0-beta.72.nupkg"]);
    packageSetVerification.Unexpected.ShouldBe(["TimeWarp.Nuru.3.0.0-beta.71.nupkg"]);

    await Task.CompletedTask;
  }

  public static async Task Empty_actual_set_reports_every_project_as_missing()
  {
    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet([], FiveProjects, Version);

    packageSetVerification.IsMatch.ShouldBeFalse();
    packageSetVerification.Missing.ShouldBe(ExpectedFileNamesFor(FiveProjects, Version));
    packageSetVerification.Unexpected.ShouldBeEmpty();

    await Task.CompletedTask;
  }
}

}
