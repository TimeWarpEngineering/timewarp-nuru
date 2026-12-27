#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the pure classifiers of ReleaseGuard that gate the dev release command.
#endregion

#region Design
// - Pure classifiers only, with no process execution; release-command.cs owns the git and gh orchestration that feeds
//   them, and --dry-run simulations exercise that wiring separately.
// - Releasable runs: ramani v1.0.0-beta.23 had a push run that built Packages-43, while HEAD was a kanban-only commit
//   whose only green run was a probe dispatch (OIDC login, no artifact). Step 8 used to stop at HEAD on the probe run;
//   it must skip runs without a live Packages-* artifact and keep walking back.
// - The step 8 helper mirrors one commit of ReleaseCommand's walk: order the commit's runs, take the first with a live
//   Packages-* artifact, and collect a skip line for each run before it.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class ReleaseGuardTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReleaseGuardTests>();

  public static async Task Failed_status_with_empty_output_refuses_release()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckWorkingTree(128, "");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("git status failed");
    guardVerdict.Reason.ShouldContain("128");

    await Task.CompletedTask;
  }

  public static async Task Empty_status_output_passes()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckWorkingTree(0, "");
    guardVerdict.Ok.ShouldBeTrue();
    guardVerdict.Reason.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Whitespace_only_status_output_passes()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckWorkingTree(0, "   \n  \t\n");
    guardVerdict.Ok.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Modified_file_status_output_fails()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckWorkingTree(0, " M file.cs\n");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("commit or stash");

    await Task.CompletedTask;
  }

  public static async Task Untracked_file_status_output_fails()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckWorkingTree(0, "?? new.cs\n");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("commit or stash");

    await Task.CompletedTask;
  }

  public static async Task Master_branch_passes()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckBranch("master");
    guardVerdict.Ok.ShouldBeTrue();
    guardVerdict.Reason.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Dev_branch_fails_naming_branch()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckBranch("dev");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("dev");

    await Task.CompletedTask;
  }

  public static async Task Null_branch_fails_naming_unknown()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckBranch(null);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("(unknown)");

    await Task.CompletedTask;
  }

  public static async Task Empty_branch_fails_naming_unknown()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckBranch("");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("(unknown)");

    await Task.CompletedTask;
  }

  public static async Task Detached_head_fails_naming_head()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckBranch("HEAD");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("HEAD");

    await Task.CompletedTask;
  }

  public static async Task Zero_ahead_zero_behind_passes()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckSync(0, 0);
    guardVerdict.Ok.ShouldBeTrue();
    guardVerdict.Reason.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Ahead_only_yields_push_message()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckSync(2, 0);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("push");

    await Task.CompletedTask;
  }

  public static async Task Behind_only_yields_pull_message()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckSync(0, 3);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("pull");

    await Task.CompletedTask;
  }

  public static async Task Ahead_and_behind_yields_diverged_message()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckSync(1, 1);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("diverged");

    await Task.CompletedTask;
  }

  public static async Task Negative_ahead_throws()
  {
    Should.Throw<ArgumentOutOfRangeException>(() => ReleaseGuard.CheckSync(-1, 0));
    await Task.CompletedTask;
  }

  public static async Task Negative_behind_throws()
  {
    Should.Throw<ArgumentOutOfRangeException>(() => ReleaseGuard.CheckSync(0, -1));
    await Task.CompletedTask;
  }

  public static async Task Tag_absent_everywhere_passes()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckTagAvailability("v1.0.0", existsLocally: false, existsOnRemote: false);
    guardVerdict.Ok.ShouldBeTrue();
    guardVerdict.Reason.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Tag_local_only_fails_naming_local()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckTagAvailability("v1.0.0", existsLocally: true, existsOnRemote: false);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("v1.0.0");
    guardVerdict.Reason.ShouldContain("locally");
    guardVerdict.Reason.ShouldContain("not on origin");
    guardVerdict.Reason.ShouldContain("git tag -d v1.0.0");
    guardVerdict.Reason.ShouldNotContain("break-glass");
    guardVerdict.Reason.ShouldNotContain("bump");

    await Task.CompletedTask;
  }

  public static async Task Tag_remote_only_fails_naming_remote()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckTagAvailability("v1.0.0", existsLocally: false, existsOnRemote: true);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("origin");
    guardVerdict.Reason.ShouldContain("not locally");
    guardVerdict.Reason.ShouldNotContain("git tag -d");

    await Task.CompletedTask;
  }

  public static async Task Tag_local_and_remote_fails_naming_both()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckTagAvailability("v1.0.0", existsLocally: true, existsOnRemote: true);
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("locally and on origin");
    guardVerdict.Reason.ShouldNotContain("git tag -d");

    await Task.CompletedTask;
  }

  public static async Task Publish_state_none_passes()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckPublishState(PublishState.None, "1.0.0");
    guardVerdict.Ok.ShouldBeTrue();
    guardVerdict.Reason.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Publish_state_all_fails_with_bump_message()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckPublishState(PublishState.All, "1.0.0");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("already released");
    guardVerdict.Reason.ShouldContain("bump");

    await Task.CompletedTask;
  }

  public static async Task Publish_state_partial_fails_with_resume_or_bump_message()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckPublishState(PublishState.Partial, "1.0.0");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("never tagged");
    guardVerdict.Reason.ShouldContain("break-glass");
    guardVerdict.Reason.ShouldContain("bump");

    await Task.CompletedTask;
  }

  public static async Task Green_head_is_the_target()
  {
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget("head", [new ReleaseTargetCommit("head", [], 101)]);
    releaseTargetVerdict.Ok.ShouldBeTrue();
    releaseTargetVerdict.TargetSha.ShouldBe("head");
    releaseTargetVerdict.RunId.ShouldBe(101);
    releaseTargetVerdict.SkippedCommitCount.ShouldBe(0);
    releaseTargetVerdict.Reason.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Kanban_only_commits_on_top_of_green_target_the_green_commit()
  {
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget
    (
      "head",
      [
        new ReleaseTargetCommit("head", ["kanban/done/416-x/task.md"], null),
        new ReleaseTargetCommit("land", ["kanban/in-progress/401-y/task.md", "kanban/done/401-y/task.md"], null),
        new ReleaseTargetCommit("empty", [], null),
        new ReleaseTargetCommit("green", [], 202)
      ]
    );
    releaseTargetVerdict.Ok.ShouldBeTrue();
    releaseTargetVerdict.TargetSha.ShouldBe("green");
    releaseTargetVerdict.RunId.ShouldBe(202);
    releaseTargetVerdict.SkippedCommitCount.ShouldBe(3);

    await Task.CompletedTask;
  }

  public static async Task Code_commit_between_head_and_green_refuses_naming_commit_and_path()
  {
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget
    (
      "head",
      [
        new ReleaseTargetCommit("head", ["kanban/done/416-x/task.md"], null),
        new ReleaseTargetCommit("code", ["kanban/a.md", "source/x.cs", "source/y.cs"], null),
        new ReleaseTargetCommit("green", [], 202)
      ]
    );
    releaseTargetVerdict.Ok.ShouldBeFalse();
    releaseTargetVerdict.TargetSha.ShouldBeNull();
    releaseTargetVerdict.Reason.ShouldNotBeNull();
    releaseTargetVerdict.Reason.ShouldContain("no successful CI run of workflow.yml with a Packages-* artifact exists for head");
    releaseTargetVerdict.Reason.ShouldContain("Commit code changes source/x.cs (and 1 more)");
    releaseTargetVerdict.Reason.ShouldContain("outside kanban/");

    await Task.CompletedTask;
  }

  public static async Task Code_commit_at_head_without_run_refuses()
  {
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget("head", [new ReleaseTargetCommit("head", ["source/x.cs"], null)]);
    releaseTargetVerdict.Ok.ShouldBeFalse();
    releaseTargetVerdict.Reason.ShouldNotBeNull();
    releaseTargetVerdict.Reason.ShouldContain("Commit head changes source/x.cs,");

    await Task.CompletedTask;
  }

  public static async Task No_green_run_in_range_refuses_with_todays_message()
  {
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget
    (
      "head",
      [
        new ReleaseTargetCommit("head", ["kanban/a.md"], null),
        new ReleaseTargetCommit("older", ["kanban/b.md"], null)
      ]
    );
    releaseTargetVerdict.Ok.ShouldBeFalse();
    releaseTargetVerdict.Reason.ShouldBe("no successful CI run of workflow.yml with a Packages-* artifact exists for head. The Release event would fail at locate-run or download-artifact — wait for CI on this commit or rerun it (gh run rerun <id>).");

    await Task.CompletedTask;
  }

  public static async Task Empty_walk_refuses()
  {
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget("head", []);
    releaseTargetVerdict.Ok.ShouldBeFalse();
    releaseTargetVerdict.Reason.ShouldNotBeNull();
    releaseTargetVerdict.Reason.ShouldContain("no successful CI run");

    await Task.CompletedTask;
  }

  public static async Task Kanban_lookalike_prefix_is_a_shipping_path()
  {
    ReleaseGuard.FindShippingPath(["kanban-tools/x.cs"]).ShouldBe("kanban-tools/x.cs");
    ReleaseGuard.FindShippingPath(["Kanban/x.md"]).ShouldBe("Kanban/x.md");
    ReleaseGuard.FindShippingPath(["kanban/x.md"]).ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Probe_dispatch_run_at_head_is_skipped_for_the_push_run_one_kanban_commit_back()
  {
    CiRunSummary probeCiRunSummary = new() { DatabaseId = 42448431673, Event = "workflow_dispatch", HeadSha = "64f9d13", CreatedAt = "2026-11-08T18:05:00Z" };
    CiRunSummary pushCiRunSummary = new() { DatabaseId = 42448301249, Event = "push", HeadSha = "0d899d7", CreatedAt = "2026-11-08T17:40:00Z" };
    Dictionary<long, IReadOnlyList<RunArtifact>> artifactsByRun = new()
    {
      [probeCiRunSummary.DatabaseId] = [],
      [pushCiRunSummary.DatabaseId] = [new RunArtifact { Id = 9001, Name = "Packages-43", Expired = false }]
    };

    List<string> skipLines = [];
    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget
    (
      "64f9d13",
      [
        new ReleaseTargetCommit("64f9d13", ["kanban/done/017-x/task.md"], ReleasableRunId([probeCiRunSummary], "64f9d13", artifactsByRun, skipLines)),
        new ReleaseTargetCommit("0d899d7", [], ReleasableRunId([pushCiRunSummary], "0d899d7", artifactsByRun, skipLines))
      ]
    );

    releaseTargetVerdict.Ok.ShouldBeTrue();
    releaseTargetVerdict.TargetSha.ShouldBe("0d899d7");
    releaseTargetVerdict.RunId.ShouldBe(42448301249);
    releaseTargetVerdict.SkippedCommitCount.ShouldBe(1);
    skipLines.ShouldBe(["skipped run 42448431673 (workflow_dispatch, no Packages-* artifact)"]);

    await Task.CompletedTask;
  }

  public static async Task Probe_dispatch_run_on_a_code_commit_refuses()
  {
    CiRunSummary probeCiRunSummary = new() { DatabaseId = 7, Event = "workflow_dispatch", HeadSha = "head", CreatedAt = "2026-11-08T18:05:00Z" };
    List<string> skipLines = [];

    ReleaseTargetVerdict releaseTargetVerdict = ReleaseGuard.SelectReleaseTarget
    (
      "head",
      [new ReleaseTargetCommit("head", ["source/x.cs"], ReleasableRunId([probeCiRunSummary], "head", new() { [7] = [] }, skipLines))]
    );

    releaseTargetVerdict.Ok.ShouldBeFalse();
    releaseTargetVerdict.Reason.ShouldNotBeNull();
    releaseTargetVerdict.Reason.ShouldContain("with a Packages-* artifact");
    releaseTargetVerdict.Reason.ShouldContain("Commit head changes source/x.cs,");
    skipLines.Count.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Push_run_with_live_packages_artifact_is_releasable()
  {
    CiRunSummary ciRunSummary = new() { DatabaseId = 5, Event = "push", HeadSha = "a" };
    CiRunPromotion.DescribeUnreleasableRun(ciRunSummary, [new RunArtifact { Id = 1, Name = "Packages-43" }]).ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Run_without_packages_artifact_names_run_and_event()
  {
    CiRunSummary ciRunSummary = new() { DatabaseId = 6, Event = "workflow_dispatch", HeadSha = "a" };
    CiRunPromotion.DescribeUnreleasableRun(ciRunSummary, [new RunArtifact { Id = 1, Name = "test-results" }])
      .ShouldBe("skipped run 6 (workflow_dispatch, no Packages-* artifact)");

    await Task.CompletedTask;
  }

  public static async Task Run_with_only_expired_packages_artifact_names_the_artifact()
  {
    CiRunSummary ciRunSummary = new() { DatabaseId = 8, Event = "push", HeadSha = "a" };
    CiRunPromotion.DescribeUnreleasableRun(ciRunSummary, [new RunArtifact { Id = 1, Name = "Packages-12", Expired = true }])
      .ShouldBe("skipped run 8 (push, Packages-* artifact expired: Packages-12)");

    await Task.CompletedTask;
  }

  private static long? ReleasableRunId
  (
    IReadOnlyList<CiRunSummary> runs,
    string sha,
    Dictionary<long, IReadOnlyList<RunArtifact>> artifactsByRun,
    List<string> skipLines
  )
  {
    foreach (CiRunSummary ciRunSummary in CiRunPromotion.OrderCandidateRuns(runs, sha))
    {
      string? skipLine = CiRunPromotion.DescribeUnreleasableRun(ciRunSummary, artifactsByRun[ciRunSummary.DatabaseId]);
      if (skipLine is null)
      {
        return ciRunSummary.DatabaseId;
      }

      skipLines.Add(skipLine);
    }

    return null;
  }

  public static async Task Matching_target_version_passes()
  {
    ReleaseGuard.CheckTargetVersion("1.0.0-beta.2", "1.0.0-beta.2", "green").Ok.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Different_target_version_fails()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckTargetVersion("1.0.0-beta.2", "1.0.0-beta.1", "green");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("1.0.0-beta.1");
    guardVerdict.Reason.ShouldContain("green");
    guardVerdict.Reason.ShouldContain("not kanban-only");

    await Task.CompletedTask;
  }

  public static async Task Unreadable_target_version_fails()
  {
    GuardVerdict guardVerdict = ReleaseGuard.CheckTargetVersion("1.0.0", null, "green");
    guardVerdict.Ok.ShouldBeFalse();
    guardVerdict.Reason.ShouldNotBeNull();
    guardVerdict.Reason.ShouldContain("unreadable");
    guardVerdict.Reason.ShouldContain("source/Directory.Build.props");
    guardVerdict.Reason.ShouldNotContain("not kanban-only");

    await Task.CompletedTask;
  }
}

}
