#!/usr/bin/env -S dotnet --

#region Purpose
// Exercise release orchestration without publishing or contacting GitHub.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class ReleasePipelineTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReleasePipelineTests>();

  public static async Task Wrong_tag_stops_before_version_lookup_or_notification()
  {
    string? originalEvent = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
    string? originalRef = Environment.GetEnvironmentVariable("GITHUB_REF_NAME");
    int originalExitCode = Environment.ExitCode;
    try
    {
      Environment.ExitCode = 0;
      Environment.SetEnvironmentVariable("GITHUB_EVENT_NAME", "release");
      Environment.SetEnvironmentVariable("GITHUB_REF_NAME", "invalid-tag");
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new();
      ReleasePipeline releasePipeline = new(testTerminal, nuGetVersionService,
        new RepoConfigService(testTerminal), new PackableProjectService(testTerminal),
        notifyAsync: (_, _) => throw new InvalidOperationException("Unexpected notification"));

      await releasePipeline.RunAsync(Directory.GetCurrentDirectory(), null, null);

      Environment.ExitCode.ShouldBe(1);
      testTerminal.OutputContains("release tag does not match source version").ShouldBeTrue();
      testTerminal.OutputContains("Step 2/6").ShouldBeFalse();
    }
    finally
    {
      Environment.SetEnvironmentVariable("GITHUB_EVENT_NAME", originalEvent);
      Environment.SetEnvironmentVariable("GITHUB_REF_NAME", originalRef);
      Environment.ExitCode = originalExitCode;
    }
  }

  public static async Task Typed_runs_keep_only_matching_non_PR_candidates_and_prefer_push()
  {
    IReadOnlyList<CiRunSummary> candidates = ReleasePipeline.Candidates(
      [
        new() { DatabaseId = 1, HeadSha = "abc", Event = "workflow_dispatch" },
        new() { DatabaseId = 2, HeadSha = "abc", Event = "pull_request" },
        new() { DatabaseId = 3, HeadSha = "other", Event = "push" },
        new() { DatabaseId = 4, HeadSha = "abc", Event = "push" }
      ], "abc");

    candidates.Count.ShouldBe(2);
    candidates[0].DatabaseId.ShouldBe(4L);
    candidates[1].DatabaseId.ShouldBe(1L);
    await Task.CompletedTask;
  }
}
}
#endif
