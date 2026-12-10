#!/usr/bin/env -S dotnet --

#region Purpose
// Pins CI mode detection for the dev CLI workflow command, including workflow_dispatch resolving to Merge.
#endregion

#region Design
// - workflow_dispatch must auto-detect Merge, never Release, so a manual dispatch cannot publish without an explicit
//   --mode release and a confirmed break-glass gate in workflow.yml.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class ModeDetectionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ModeDetectionTests>();

  public static async Task Pull_request_auto_detects_pr()
  {
    CiModeDetector.DetermineMode(null, "pull_request").ShouldBe(CiMode.Pr);
    await Task.CompletedTask;
  }

  public static async Task Push_auto_detects_merge()
  {
    CiModeDetector.DetermineMode(null, "push").ShouldBe(CiMode.Merge);
    await Task.CompletedTask;
  }

  public static async Task Release_event_auto_detects_release()
  {
    CiModeDetector.DetermineMode(null, "release").ShouldBe(CiMode.Release);
    await Task.CompletedTask;
  }

  public static async Task Workflow_dispatch_auto_detects_merge_not_release()
  {
    CiModeDetector.DetermineMode(null, "workflow_dispatch").ShouldBe(CiMode.Merge);
    await Task.CompletedTask;
  }

  public static async Task Null_event_name_defaults_to_pr()
  {
    CiModeDetector.DetermineMode(null, null).ShouldBe(CiMode.Pr);
    await Task.CompletedTask;
  }

  public static async Task Schedule_event_defaults_to_pr()
  {
    CiModeDetector.DetermineMode(null, "schedule").ShouldBe(CiMode.Pr);
    await Task.CompletedTask;
  }

  public static async Task Merge_group_event_defaults_to_pr()
  {
    CiModeDetector.DetermineMode(null, "merge_group").ShouldBe(CiMode.Pr);
    await Task.CompletedTask;
  }

  public static async Task Explicit_pr_wins()
  {
    CiModeDetector.DetermineMode("pr", "push").ShouldBe(CiMode.Pr);
    await Task.CompletedTask;
  }

  public static async Task Explicit_merge_wins()
  {
    CiModeDetector.DetermineMode("merge", "pull_request").ShouldBe(CiMode.Merge);
    await Task.CompletedTask;
  }

  public static async Task Explicit_release_wins()
  {
    CiModeDetector.DetermineMode("release", "pull_request").ShouldBe(CiMode.Release);
    await Task.CompletedTask;
  }

  public static async Task Explicit_mode_is_case_insensitive()
  {
    CiModeDetector.DetermineMode("RELEASE", "pull_request").ShouldBe(CiMode.Release);
    await Task.CompletedTask;
  }

  public static async Task Bogus_explicit_mode_throws()
  {
    ArgumentException argumentException = Should.Throw<ArgumentException>(() => CiModeDetector.DetermineMode("bogus", "push"));
    argumentException.Message.ShouldContain("Valid values");
    await Task.CompletedTask;
  }

  public static async Task Whitespace_explicit_mode_throws()
  {
    Should.Throw<ArgumentException>(() => CiModeDetector.DetermineMode("   ", "push"));
    await Task.CompletedTask;
  }

  public static async Task Empty_explicit_mode_falls_through_to_event_detection()
  {
    CiModeDetector.DetermineMode("", "push").ShouldBe(CiMode.Merge);
    await Task.CompletedTask;
  }

  public static async Task Explicit_release_overrides_workflow_dispatch_auto_merge()
  {
    CiModeDetector.DetermineMode("release", "workflow_dispatch").ShouldBe(CiMode.Release);
    await Task.CompletedTask;
  }

  public static async Task Explicit_merge_overrides_release_event()
  {
    CiModeDetector.DetermineMode("merge", "release").ShouldBe(CiMode.Merge);
    await Task.CompletedTask;
  }
}

}
