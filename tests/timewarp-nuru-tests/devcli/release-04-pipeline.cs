#!/usr/bin/env -S dotnet --

#region Purpose
// Exercise release orchestration without publishing or contacting GitHub.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.IO.Compression;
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

  public static Task Notify_once_after_both_packages_reach_the_feed() =>
    ExercisePushAsync(failSecondPush: false);

  public static Task Failed_second_push_skips_notification() =>
    ExercisePushAsync(failSecondPush: true);

  private static async Task ExercisePushAsync(bool failSecondPush)
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("release-push-");
    try
    {
      string feed = repoDirectoryInfo.CreateSubdirectory("feed").FullName;
      string packages = repoDirectoryInfo.CreateSubdirectory("artifacts/packages").FullName;
      PackableProject[] projects = [new("First.csproj", "First"), new("Second.csproj", "Second")];
      const string Version = "1.2.3";
      foreach (PackableProject packableProject in projects)
      {
        string path = Path.Combine(packages, $"{packableProject.PackageId}.{Version}.nupkg");
        if (failSecondPush && packableProject.PackageId == "Second")
        {
          await File.WriteAllTextAsync(path, "invalid archive");
          continue;
        }

        using ZipArchive zipArchive = ZipFile.Open(path, ZipArchiveMode.Create);
        using StreamWriter streamWriter = new(zipArchive.CreateEntry($"{packableProject.PackageId}.nuspec").Open());
        await streamWriter.WriteAsync($"<package><metadata><id>{packableProject.PackageId}</id><version>{Version}</version><authors>Test</authors><description>Fixture</description></metadata></package>");
      }

      int notifications = 0;
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new();
      ReleasePipeline releasePipeline = new(testTerminal, nuGetVersionService,
        new RepoConfigService(testTerminal), new PackableProjectService(testTerminal),
        feed, (published, version) =>
        {
          notifications++;
          published.ShouldBe(projects);
          version.ShouldBe(Version);
          foreach (PackableProject packableProject in projects)
          {
            File.Exists(Path.Combine(feed, $"{packableProject.PackageId}.{Version}.nupkg")).ShouldBeTrue();
          }

          return Task.CompletedTask;
        });

      if (failSecondPush)
      {
        InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(() =>
          releasePipeline.PushAndNotifyAsync(repoDirectoryInfo.FullName, projects, Version, null));
        invalidOperationException.Message.ShouldContain("Failed to push Second");
        File.Exists(Path.Combine(feed, $"First.{Version}.nupkg")).ShouldBeTrue();
        notifications.ShouldBe(0);
      }
      else
      {
        await releasePipeline.PushAndNotifyAsync(repoDirectoryInfo.FullName, projects, Version, null);
        notifications.ShouldBe(1);
      }
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Typed_runs_keep_only_matching_non_PR_candidates_and_prefer_push()
  {
    IReadOnlyList<CiRunSummary> candidates = CiRunLookup.Candidates(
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
