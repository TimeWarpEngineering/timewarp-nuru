#!/usr/bin/env -S dotnet --

#region Purpose
// Pins SemVer 2.0 pre-release ordering and published-version membership for the check-version release gate
// (task 454-022).
#endregion

#region Design
// - The release gate must rank beta.9 below beta.10 (SemVer 2.0 section 11 numeric identifier comparison).
// - Membership checks the full published-versions list, not just the last entry; a version older than the latest must
//   still be found.
// - Date-stamped prerelease identifiers exceed Int32 and Int64 range, so comparison must not crash.
// - Malformed input such as "1.0.0-" must not crash the gate; the empty identifier is treated as lowest.
// - Numeric identifiers compare numerically (007 equals 7), and NuGet normalization makes 1.0, 1.0.0, and 1.0.0.0 equal.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class VersionComparisonTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<VersionComparisonTests>();

  public static async Task Release_greater_than_prerelease()
  {
    NuGetVersionService.CompareVersions("1.0.0-beta", "1.0.0").ShouldBeLessThan(0);
    await Task.CompletedTask;
  }

  public static async Task Numeric_prerelease_identifiers_compare_numerically()
  {
    NuGetVersionService.CompareVersions("1.0.0-beta.2", "1.0.0-beta.10").ShouldBeLessThan(0);
    NuGetVersionService.CompareVersions("1.0.0-beta.10", "1.0.0-beta.2").ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task Alpha_less_than_beta()
  {
    NuGetVersionService.CompareVersions("1.0.0-alpha", "1.0.0-beta").ShouldBeLessThan(0);
    await Task.CompletedTask;
  }

  public static async Task Shorter_prerelease_less_than_longer_prefix()
  {
    NuGetVersionService.CompareVersions("1.0.0-beta", "1.0.0-beta.1").ShouldBeLessThan(0);
    await Task.CompletedTask;
  }

  public static async Task Build_metadata_ignored()
  {
    NuGetVersionService.CompareVersions("1.2.0+build", "1.2.0").ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Case_insensitive_prerelease()
  {
    NuGetVersionService.CompareVersions("1.0.0-BETA", "1.0.0-beta").ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Missing_parts_normalized_to_zero()
  {
    NuGetVersionService.CompareVersions("1.0", "1.0.0").ShouldBe(0);
    NuGetVersionService.CompareVersions("1.0.0", "1.0.0.0").ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Published_returns_true_when_version_in_list()
  {
    NuGetVersionService.IsVersionPublished("1.2.0", ["1.2.0", "1.3.0"]).ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Published_returns_false_when_version_not_in_list()
  {
    NuGetVersionService.IsVersionPublished("1.2.0", ["1.3.0"]).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Published_matches_prerelease_against_full_list()
  {
    NuGetVersionService
      .IsVersionPublished("1.0.0-beta.71", ["1.0.0-beta.70", "1.0.0-beta.71"])
      .ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Huge_numeric_identifiers_do_not_overflow()
  {
    NuGetVersionService.CompareVersions("1.0.0-ci.20260707191500", "1.0.0-ci.20260707191501")
      .ShouldBeLessThan(0);
    NuGetVersionService.CompareVersions("1.0.0-ci.99999999999999999999", "1.0.0-ci.9")
      .ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Malformed_empty_prerelease_does_not_crash()
  {
    Should.NotThrow(() => NuGetVersionService.CompareVersions("1.0.0-", "1.0.0-beta"));
    Should.NotThrow(() => NuGetVersionService.IsVersionPublished("1.0.0", ["1.0.0-", "1.0.0"]));
    NuGetVersionService.IsVersionPublished("1.0.0", ["1.0.0-", "1.0.0"]).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Leading_zeros_compare_numerically()
  {
    NuGetVersionService.CompareVersions("1.0.0-beta.007", "1.0.0-beta.7").ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Published_ignores_build_metadata()
  {
    NuGetVersionService.IsVersionPublished("1.2.0+build", ["1.2.0"]).ShouldBeTrue();
    await Task.CompletedTask;
  }
}

}
