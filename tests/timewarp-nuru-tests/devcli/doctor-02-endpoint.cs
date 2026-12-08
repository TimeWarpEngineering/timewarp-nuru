#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the shared `doctor` route (kanban task 611): its options parse, a check the repo
// registers through DevDoctorChecks.AddRepoChecks runs after the common checks, and the route
// sets exit code 1 on a failed check and prints the --json report.
#endregion

// Guarded ENTIRELY by #if !JARIBU_MULTI, like audit-02-endpoint: it maps DoctorCommand, whose
// endpoint file is compiled into this directory's standalone runfiles
// (tests/timewarp-nuru-tests/devcli/Directory.Build.props) but not into the tests/ci-tests
// multi-mode assembly, and it implements DevDoctorChecks.AddRepoChecks, which a compilation can
// do only once. Listed in CiTestExcludes and run by tests/ci-standalone/run-standalone-tests.cs.
// Every route run uses --only repo-test, so no common check (process starts, PATH lookups)
// runs here. Manual:
//   dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-02-endpoint.cs

#if !JARIBU_MULTI
return await RunAllTests();

namespace DevCli
{
  internal static partial class DevDoctorChecks
  {
    static partial void AddRepoChecks(List<IDevDoctorCheck> checks) => checks.Add(new TimeWarp.Nuru.Tests.DevCli.RepoTestDoctorCheck());
  }
}

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Text.Json;
using global::DevCli;

/// <summary>
/// Routes <c>doctor</c> through a NuruApp with this file's repo check registered.
/// </summary>
[TestTag("DevCli")]
public class DoctorEndpointTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DoctorEndpointTests>();

  public static async Task Registered_repo_check_runs_after_the_common_checks()
  {
    IReadOnlyList<IDevDoctorCheck> all = DevDoctorChecks.All();

    all.Count.ShouldBe(DevDoctorChecks.Common().Count + 1);
    all[^1].Name.ShouldBe(RepoTestDoctorCheck.CheckName);
    all.Select(check => check.Area).ShouldContain(DevDoctorChecks.DotNetArea);

    await Task.CompletedTask;
  }

  public static async Task Doctor_only_runs_the_repo_check()
  {
    RepoTestDoctorCheck.Reset(DevDoctorCheckResult.Pass("repo check passed"));

    (int exitCode, string output) = await RunAsync(["doctor", "--only", RepoTestDoctorCheck.CheckArea]);

    exitCode.ShouldBe(0);
    output.ShouldContain(RepoTestDoctorCheck.CheckName);
    output.ShouldContain("repo check passed");
    output.ShouldContain("dev doctor: 1 passed, 0 warned, 0 failed");
    RepoTestDoctorCheck.Runs.ShouldBe(1);
  }

  public static async Task Doctor_sets_exit_code_one_on_a_failed_check()
  {
    RepoTestDoctorCheck.Reset(DevDoctorCheckResult.Fail("repo check failed", "do the thing", DevDoctorFix.NeedsHuman));

    (int exitCode, string _) = await RunAsync(["doctor", "--only", RepoTestDoctorCheck.CheckArea]);

    exitCode.ShouldBe(1);
  }

  public static async Task Doctor_json_prints_the_report()
  {
    RepoTestDoctorCheck.Reset(DevDoctorCheckResult.Warn("repo check warned", "fix it", DevDoctorFix.Local));

    (int exitCode, string output) = await RunAsync(["doctor", "--only", RepoTestDoctorCheck.CheckArea, "--json"]);

    exitCode.ShouldBe(0);
    using JsonDocument document = JsonDocument.Parse(output);
    document.RootElement.GetProperty("warned").GetInt32().ShouldBe(1);
    JsonElement entry = document.RootElement.GetProperty("checks")[0];
    entry.GetProperty("name").GetString().ShouldBe(RepoTestDoctorCheck.CheckName);
    entry.GetProperty("fix").GetString().ShouldBe("local");
  }

  public static async Task Doctor_fix_runs_the_repo_fix_and_checks_again()
  {
    RepoTestDoctorCheck.Reset
    (
      DevDoctorCheckResult.Warn("cache is stale", "clear it", DevDoctorFix.Local),
      DevDoctorCheckResult.Pass("cache is clear")
    );

    (int exitCode, string output) = await RunAsync(["doctor", "--fix", "--only", RepoTestDoctorCheck.CheckArea]);

    exitCode.ShouldBe(0);
    RepoTestDoctorCheck.Fixes.ShouldBe(1);
    RepoTestDoctorCheck.Runs.ShouldBe(2);
    output.ShouldContain("cache is clear");
  }

  public static async Task Doctor_skip_of_every_area_runs_nothing()
  {
    RepoTestDoctorCheck.Reset(DevDoctorCheckResult.Pass("unused"));

    (int exitCode, string output) = await RunAsync(["doctor", "--skip", "dotnet,dev-cli,nuget,tools,repo-test"]);

    exitCode.ShouldBe(0);
    RepoTestDoctorCheck.Runs.ShouldBe(0);
    output.ShouldContain("dev doctor: 0 passed, 0 warned, 0 failed");
  }

  public static async Task Doctor_help_lists_its_options()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map<DoctorCommand>()
      .Build();

    await app.RunAsync(["doctor", "--help"]);

    terminal.OutputContains("--fix").ShouldBeTrue();
    terminal.OutputContains("--json").ShouldBeTrue();
    terminal.OutputContains("--only").ShouldBeTrue();
    terminal.OutputContains("--skip").ShouldBeTrue();
  }

  private static async Task<(int ExitCode, string Output)> RunAsync(string[] args)
  {
    int originalExitCode = Environment.ExitCode;
    try
    {
      Environment.ExitCode = 0;
      using TestTerminal terminal = new();
      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map<DoctorCommand>()
        .Build();

      int exitCode = await app.RunAsync(args);
      return (exitCode != 0 ? exitCode : Environment.ExitCode, terminal.Output);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }
  }
}

/// <summary>The repo check this file registers; tests set its results through <see cref="Reset"/>.</summary>
internal sealed class RepoTestDoctorCheck : IDevDoctorCheck
{
  public const string CheckName = "repo-test-check";
  public const string CheckArea = "repo-test";

  private static DevDoctorCheckResult[] Results = [DevDoctorCheckResult.Pass("default")];

  public static int Runs { get; private set; }

  public static int Fixes { get; private set; }

  public string Name => CheckName;

  public string Area => CheckArea;

  public static void Reset(params DevDoctorCheckResult[] results)
  {
    Results = results;
    Runs = 0;
    Fixes = 0;
  }

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    DevDoctorCheckResult result = Results[Math.Min(Runs, Results.Length - 1)];
    Runs++;
    return ValueTask.FromResult(result);
  }

  public ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    Fixes++;
    return ValueTask.FromResult(DevDoctorFixOutcome.Done("repo fix ran"));
  }
}

} // namespace TimeWarp.Nuru.Tests.DevCli
#endif
