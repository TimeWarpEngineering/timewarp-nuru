#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-search/timewarp-nuru-search.csproj

#region Purpose
// Pins the `--cli` key: `nuru search --cli` and `nuru index clear --cli` accept the app name (WithName) or
// the executable name of an indexed CLI (task 534).
#endregion

#region Design
// An app built with WithName("probe") from an executable named core-routing was indexed, and `nuru search --cli
// core-routing` found nothing: the filter compared the value to the app name only, while auto-index had resolved it as
// an executable on PATH. Both names now select the CLI.
// "tool" can be one CLI's app name and another CLI's executable name, which must stay unambiguous.
// End to end through the real tool, `--cli <executable name>` auto-indexes from PATH, finds the route, and does not
// index again on the next search; `--cli <app name>` finds the same route.
// The fake executable is a shell script in a temp directory and every index is in memory or under a temp HOME, so
// ~/.nuru is never touched.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Search
{

using System.Runtime.Versioning;
using Microsoft.Extensions.Logging.Abstractions;
using TimeWarp.Amuru;
using TimeWarp.Nuru.Search.Endpoints;
using TimeWarp.Nuru.Search.Services;
using TimeWarp.Terminal;

[TestTag("Search")]
public class CliKeyTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CliKeyTests>();

  private const string AppName = "probe";
  private const string ExecutableName = "core-routing-534";

  [UnsupportedOSPlatform("windows")]
  private static string WriteFakeCli(string directory, string version = "1.0.0")
  {
    string path = Path.Combine(directory, ExecutableName);
    string json = $$"""
      {"name":"{{AppName}}","version":"{{version}}","endpoints":[{"pattern":"add {x:int} {y:int}","groupPath":[],"description":"Add two integers","kind":"command","parameters":[],"options":[]}]}
      """;

    File.WriteAllText(path, $"#!/bin/sh\ncat <<'JSON'\n{json}\nJSON\n");
    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    return path;
  }

  private static EndpointCapability AddEndpoint() => new()
  {
    Pattern = "add {x:int} {y:int}",
    GroupPath = [],
    Description = "Add two integers",
    Kind = EndpointKind.Command,
    Parameters = [],
    Options = []
  };

  public static async Task Should_find_cli_by_app_name_and_by_executable_name()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
    await searchIndex.IndexCliAsync(AppName, "1.0.0", [AddEndpoint()], $"/opt/tools/{ExecutableName}");

    (await searchIndex.SearchAsync("integers", AppName)).Single().CliName.ShouldBe(AppName);
    (await searchIndex.SearchAsync("integers", ExecutableName)).Single().CliName.ShouldBe(AppName);
    (await searchIndex.SearchAsync("integers", "no-such-cli")).Count.ShouldBe(0);
  }

  public static async Task Should_match_executable_name_without_extension()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
    await searchIndex.IndexCliAsync(AppName, "1.0.0", [AddEndpoint()], $"/opt/tools/{ExecutableName}.exe");

    (await searchIndex.ResolveCliNamesAsync(ExecutableName)).ShouldBe([AppName]);
    (await searchIndex.ResolveCliNamesAsync($"{ExecutableName}.exe")).ShouldBe([AppName]);
  }

  public static async Task Should_prefer_exact_app_name_over_executable_name()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");

    await searchIndex.IndexCliAsync("tool", "1.0.0", [AddEndpoint()], "/opt/tools/tool-exe");
    await searchIndex.IndexCliAsync("other", "1.0.0", [AddEndpoint()], "/opt/tools/tool");

    (await searchIndex.ResolveCliNamesAsync("tool")).ShouldBe(["tool"]);
    (await searchIndex.SearchAsync("integers", "tool")).Single().CliName.ShouldBe("tool");
  }

  public static async Task Should_match_every_cli_sharing_an_executable_name()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
    await searchIndex.IndexCliAsync("alpha", "1.0.0", [AddEndpoint()], "/a/bin/tool");
    await searchIndex.IndexCliAsync("beta", "1.0.0", [AddEndpoint()], "/b/bin/tool");
    await searchIndex.IndexCliAsync("gamma", "1.0.0", [AddEndpoint()], "/c/bin/other");

    (await searchIndex.ResolveCliNamesAsync("tool")).OrderBy(n => n, StringComparer.Ordinal).ShouldBe(["alpha", "beta"]);
    (await searchIndex.SearchAsync("integers", "tool")).Count.ShouldBe(2);
  }

  public static async Task Should_not_match_rows_without_a_stored_path_by_executable_name()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
    await searchIndex.IndexCliAsync(AppName, "1.0.0", [AddEndpoint()]);

    (await searchIndex.ResolveCliNamesAsync(ExecutableName)).Count.ShouldBe(0);
    (await searchIndex.ResolveCliNamesAsync(AppName)).ShouldBe([AppName]);
  }

  public static async Task Should_clear_cli_by_executable_name()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
    await searchIndex.IndexCliAsync(AppName, "1.0.0", [AddEndpoint()], $"/opt/tools/{ExecutableName}");
    using TestTerminal testTerminal = new();
    IndexClearCommand.Handler handler = new(searchIndex, testTerminal);

    await handler.Handle(new IndexClearCommand { Cli = ExecutableName, Force = true }, CancellationToken.None);

    testTerminal.OutputContains($"Cleared index for CLI: {AppName}").ShouldBeTrue(testTerminal.Output);
    (await searchIndex.ListClisAsync()).Count.ShouldBe(0);
  }

  public static async Task Should_report_no_match_when_clearing_unknown_cli()
  {
    await using SearchIndex searchIndex = new(NullLogger<SearchIndex>.Instance, ":memory:");
    await searchIndex.IndexCliAsync(AppName, "1.0.0", [AddEndpoint()], $"/opt/tools/{ExecutableName}");
    using TestTerminal testTerminal = new();
    IndexClearCommand.Handler handler = new(searchIndex, testTerminal);

    await handler.Handle(new IndexClearCommand { Cli = "no-such-cli", Force = true }, CancellationToken.None);

    testTerminal.OutputContains("No indexed CLI matches: no-such-cli").ShouldBeTrue(testTerminal.Output);
    (await searchIndex.ListClisAsync()).Count.ShouldBe(1);
  }

  public static async Task Should_auto_index_by_executable_name_then_search_by_either_name()
  {
    if (OperatingSystem.IsWindows())
    {
      return;
    }

    string root = Path.Combine(Path.GetTempPath(), $"nuru-search-534-{Guid.NewGuid():N}");
    string home = Path.Combine(root, "home");
    string bin = Path.Combine(root, "bin");
    Directory.CreateDirectory(home);
    Directory.CreateDirectory(bin);

    try
    {
      WriteFakeCli(bin);
      string path = $"{bin}{Path.PathSeparator}{Environment.GetEnvironmentVariable("PATH")}";

      CommandOutput firstCommandOutput = await RunSearchAsync(home, path, "--cli", ExecutableName, "integers");
      firstCommandOutput.Stdout.ShouldContain($"Auto-indexed {AppName} v1.0.0 (1 endpoints)");
      firstCommandOutput.Stdout.ShouldContain($"  add {{x:int}} {{y:int}} [{AppName}]");

      CommandOutput secondCommandOutput = await RunSearchAsync(home, path, "--cli", ExecutableName, "integers");
      secondCommandOutput.Stdout.ShouldNotContain("Auto-indexed");
      secondCommandOutput.Stdout.ShouldContain($"  add {{x:int}} {{y:int}} [{AppName}]");

      CommandOutput byAppNameCommandOutput = await RunSearchAsync(home, path, "--cli", AppName, "integers");
      byAppNameCommandOutput.Stdout.ShouldNotContain("Auto-indexed");
      byAppNameCommandOutput.Stdout.ShouldContain($"  add {{x:int}} {{y:int}} [{AppName}]");

      string executable = WriteFakeCli(bin, "2.0.0");
      File.SetLastWriteTimeUtc(executable, DateTime.UtcNow.AddMinutes(1));
      CommandOutput upgradedCommandOutput = await RunSearchAsync(home, path, "--cli", AppName, "--version", "integers");
      upgradedCommandOutput.Stdout.ShouldContain($"Auto-indexed {AppName} v2.0.0");
      upgradedCommandOutput.Stdout.ShouldContain($"[{AppName}@2.0.0]");
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  private static async Task<CommandOutput> RunSearchAsync(string home, string path, params string[] arguments)
  {
    string searchDll = Path.Combine(AppContext.BaseDirectory, "TimeWarp.Nuru.Search.dll");

    CommandOutput commandOutput = await DotNet.Builder()
      .WithArguments([searchDll, "search", .. arguments])
      .WithEnvironmentVariable("HOME", home)
      .WithEnvironmentVariable("USERPROFILE", home)
      .WithEnvironmentVariable("PATH", path)
      .WithNoValidation()
      .CaptureAsync();

    commandOutput.Success.ShouldBeTrue($"nuru search exited {commandOutput.ExitCode}: {commandOutput.Stderr}");
    return commandOutput;
  }
}

}
