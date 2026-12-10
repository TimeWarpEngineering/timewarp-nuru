#!/usr/bin/env -S dotnet --

#region Purpose
// Pins CiRunPromotion.SelectPackagesArtifact, which picks the packages artifact from a CI run.
#endregion

#region Design
// - workflow.yml uploads the nupkg set as Packages-{run_number}. The REST API keeps listing an expired artifact
//   (expired=true, not downloadable) rather than omitting it, so Expired is distinguished from NoneMatching.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class ArtifactSelectionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ArtifactSelectionTests>();

  public static async Task Single_live_match_is_found()
  {
    RunArtifact runArtifact = new() { Id = 1, Name = "Packages-42", Expired = false };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([runArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.Found);
    packagesArtifactOutcome.RunArtifact.ShouldBe(runArtifact);
    packagesArtifactOutcome.ExpiredNames.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task No_matching_name_yields_none_matching()
  {
    RunArtifact unrelatedRunArtifact = new() { Id = 1, Name = "coverage-report", Expired = false };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([unrelatedRunArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.NoneMatching);
    packagesArtifactOutcome.RunArtifact.ShouldBeNull();
    packagesArtifactOutcome.ExpiredNames.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task Empty_artifact_list_yields_none_matching()
  {
    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.NoneMatching);
    packagesArtifactOutcome.RunArtifact.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Only_expired_match_yields_expired_with_names()
  {
    RunArtifact expiredRunArtifact = new() { Id = 1, Name = "Packages-40", Expired = true };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([expiredRunArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.Expired);
    packagesArtifactOutcome.RunArtifact.ShouldBeNull();
    packagesArtifactOutcome.ExpiredNames.ShouldBe(["Packages-40"]);

    await Task.CompletedTask;
  }

  public static async Task Mixed_expired_and_live_prefers_the_live_one()
  {
    RunArtifact expiredRunArtifact = new() { Id = 1, Name = "Packages-40", Expired = true };
    RunArtifact liveRunArtifact = new() { Id = 2, Name = "Packages-41", Expired = false };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([expiredRunArtifact, liveRunArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.Found);
    packagesArtifactOutcome.RunArtifact.ShouldBe(liveRunArtifact);
    packagesArtifactOutcome.ExpiredNames.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task Multiple_live_matches_pick_highest_id()
  {
    RunArtifact lowerRunArtifact = new() { Id = 5, Name = "Packages-a", Expired = false };
    RunArtifact higherRunArtifact = new() { Id = 9, Name = "Packages-b", Expired = false };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([lowerRunArtifact, higherRunArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.Found);
    packagesArtifactOutcome.RunArtifact.ShouldBe(higherRunArtifact);

    await Task.CompletedTask;
  }

  public static async Task Non_matching_names_are_ignored_even_when_mixed_with_a_live_match()
  {
    RunArtifact unrelatedRunArtifact = new() { Id = 1, Name = "coverage-report", Expired = false };
    RunArtifact liveRunArtifact = new() { Id = 2, Name = "Packages-42", Expired = false };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([unrelatedRunArtifact, liveRunArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.Found);
    packagesArtifactOutcome.RunArtifact.ShouldBe(liveRunArtifact);

    await Task.CompletedTask;
  }

  public static async Task Name_prefix_match_is_case_sensitive_ordinal()
  {
    RunArtifact lowercasePrefixRunArtifact = new() { Id = 1, Name = "packages-42", Expired = false };

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact([lowercasePrefixRunArtifact]);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.NoneMatching);

    await Task.CompletedTask;
  }
}

}
