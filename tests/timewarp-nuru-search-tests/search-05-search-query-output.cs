#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-search/timewarp-nuru-search.csproj
#:property TimeWarpMediatorNamespace=TimeWarp.Nuru.Tests.Search.Generated

#region Purpose
// Pins that `nuru search` writes only the human listing and does not append a serialized JSON array to
// stdout (task 482-009). Also checks how --capabilities --search reports tool failures.
#endregion

#region Design
// `nuru search` used to write the human listing and then return SearchResult[], which the generated invoker
// serialized and appended to stdout as a JSON array. The listing must be the only stdout, for both a hit and a miss.
// The real TimeWarp.Nuru.Search assembly runs as a child process, because its generated invoker lives in that
// assembly, against an index seeded under a temporary HOME, so ~/.nuru is never touched.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Search
{

using Microsoft.Extensions.Logging.Abstractions;
using TimeWarp.Amuru;
using TimeWarp.Nuru.Search.Services;

[TestTag("Search")]
public class SearchQueryOutputTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SearchQueryOutputTests>();

  private static async Task<string> SeedHomeAsync()
  {
    string home = Path.Combine(Path.GetTempPath(), $"nuru-search-482-009-{Guid.NewGuid():N}");
    string indexPath = DatabasePath.EnsureIndexPath(Path.Combine(home, ".nuru"));

    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, indexPath);

    await searchIndex.IndexCliAsync("mycli", "1.2.3", "{}",
    [
      new EndpointCapability
      {
        Pattern = "deploy {env}",
        GroupPath = [],
        Description = "Deploy hello world",
        Kind = EndpointKind.Command,
        Parameters = [],
        Options = []
      }
    ]);

    return home;
  }

  private static async Task<CommandOutput> RunToolAsync(params string[] arguments)
  {
    string home = await SeedHomeAsync();

    try
    {
      string searchDll = Path.Combine(AppContext.BaseDirectory, "TimeWarp.Nuru.Search.dll");

      return await DotNet.Builder()
        .WithArguments([searchDll, .. arguments])
        .WithEnvironmentVariable("HOME", home)
        .WithEnvironmentVariable("USERPROFILE", home)
        .WithNoValidation()
        .CaptureAsync();
    }
    finally
    {
      Directory.Delete(home, recursive: true);
    }
  }

  private static async Task<string> RunSearchAsync(params string[] terms)
  {
    CommandOutput commandOutput = await RunToolAsync(["search", .. terms]);
    commandOutput.Success.ShouldBeTrue(commandOutput.Stderr);
    return commandOutput.Stdout;
  }

  public static async Task Should_distinguish_failed_capability_search_from_missing_tool()
  {
    if (OperatingSystem.IsWindows())
      return;

    string home = Directory.CreateTempSubdirectory("nuru-capability-search-").FullName;
    try
    {
      Task<CommandOutput> RunCapabilitySearchAsync() => DotNet.Builder()
        .WithArguments([Path.Combine(AppContext.BaseDirectory, "TimeWarp.Nuru.Search.dll"), "--capabilities", "--search", "deploy"])
        .WithEnvironmentVariable("HOME", home)
        .WithEnvironmentVariable("USERPROFILE", home)
        .WithEnvironmentVariable("PATH", home)
        .WithNoValidation()
        .CaptureAsync();

      CommandOutput missingCommandOutput = await RunCapabilitySearchAsync();
      missingCommandOutput.ExitCode.ShouldBe(1);
      missingCommandOutput.Stderr.ShouldContain("dotnet tool install --global TimeWarp.Nuru.Search");

      string path = Path.Combine(home, "nuru");
      await File.WriteAllTextAsync(path, "#!/bin/sh\necho 'search index unavailable' >&2\nexit 1\n");
      File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

      CommandOutput failedCommandOutput = await RunCapabilitySearchAsync();
      failedCommandOutput.ExitCode.ShouldBe(1);
      failedCommandOutput.Stderr.TrimEnd().ShouldBe("search index unavailable");
    }
    finally
    {
      Directory.Delete(home, recursive: true);
    }
  }

  public static async Task Should_report_search_and_rebuild_failures_on_stderr()
  {
    CommandOutput missingCommandOutput = await RunToolAsync("search", "--cli", "missing-nuru-cli-654", "--query", "deploy");
    missingCommandOutput.ExitCode.ShouldBe(1);
    missingCommandOutput.Stderr.ShouldContain("missing-nuru-cli-654");
    missingCommandOutput.Stdout.ShouldBeEmpty();

    CommandOutput emptyCommandOutput = await RunToolAsync("search");
    emptyCommandOutput.ExitCode.ShouldBe(1);
    emptyCommandOutput.Stderr.ShouldContain("No search query provided");

    CommandOutput rebuildCommandOutput = await RunToolAsync("index", "rebuild", "--all");
    rebuildCommandOutput.ExitCode.ShouldBe(1);
    rebuildCommandOutput.Stderr.ShouldContain("mycli");
    rebuildCommandOutput.Stdout.ShouldContain("1 failed");
  }

  public static async Task Should_print_listing_without_json_array_for_hit()
  {
    string stdout = await RunSearchAsync("deploy");

    stdout.ShouldContain("Found 1 result(s):");
    stdout.ShouldContain("  deploy {env} [mycli]");
    stdout.TrimEnd().ShouldEndWith("    Deploy hello world");
    stdout.ShouldNotContain("[{");
  }

  public static async Task Should_print_only_no_results_line_for_miss()
  {
    string stdout = await RunSearchAsync("nonexistentzzz");

    stdout.TrimEnd().ShouldBe("No results found.");
    stdout.ShouldNotContain("[]");
  }
}

}
