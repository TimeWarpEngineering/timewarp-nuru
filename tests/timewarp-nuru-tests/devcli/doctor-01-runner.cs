#!/usr/bin/env -S dotnet --

#region Purpose
// Pins DevDoctorRunner, the engine behind `dev doctor` (kanban task 611): exit code 1 only on a
// failed check, the --json report shape, --only/--skip selection, and the --fix rules (a Local
// fix runs and the check runs again; a NeedsHuman fix never runs).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Text.Json;
using global::DevCli;

/// <summary>
/// DevDoctorRunner driven with fake checks. DoctorCommand passes DevDoctorChecks.All() to the
/// same runner and copies a non-zero ExitCode to Environment.ExitCode; the route and a
/// repo-registered check are in doctor-02-endpoint.cs.
/// </summary>
[TestTag("DevCli")]
public class DevDoctorRunnerTests
{
  private static readonly DevDoctorContext Context = new(Environment.CurrentDirectory);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevDoctorRunnerTests>();

  public static async Task Failed_check_exits_one()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck after = new("after-check", "tools", DevDoctorCheckResult.Pass("fine"));
    IDevDoctorCheck[] checks =
    [
      new FakeDoctorCheck("broken-check", "tools", DevDoctorCheckResult.Fail("gh is not on PATH", "install gh", DevDoctorFix.NeedsHuman)),
      after
    ];

    DevDoctorReport report = await DevDoctorRunner.RunAsync(checks, Context, new DevDoctorOptions(), terminal, CancellationToken.None);

    report.ExitCode.ShouldBe(1);
    report.Failed.ShouldBe(1);
    report.Passed.ShouldBe(1);
    after.RunCount.ShouldBe(1);
    terminal.OutputContains("FAIL").ShouldBeTrue();
    terminal.OutputContains("gh is not on PATH").ShouldBeTrue();
    terminal.OutputContains("remedy: install gh").ShouldBeTrue();
    terminal.OutputContains("run it yourself; --fix does not").ShouldBeTrue();
    terminal.OutputContains("dev doctor: 1 passed, 0 warned, 1 failed").ShouldBeTrue();
  }

  public static async Task Warnings_only_exit_zero()
  {
    using TestTerminal terminal = new();
    IDevDoctorCheck[] checks =
    [
      new FakeDoctorCheck("stale-check", "dev-cli", DevDoctorCheckResult.Warn("./bin/dev is older", "./bin/dev self-install", DevDoctorFix.Local)),
      new FakeDoctorCheck("fine-check", "tools", DevDoctorCheckResult.Pass("fine"))
    ];

    DevDoctorReport report = await DevDoctorRunner.RunAsync(checks, Context, new DevDoctorOptions(), terminal, CancellationToken.None);

    report.ExitCode.ShouldBe(0);
    report.Warned.ShouldBe(1);
    terminal.OutputContains("WARN").ShouldBeTrue();
    terminal.OutputContains("dev doctor --fix runs this").ShouldBeTrue();
    terminal.OutputContains("dev doctor: 1 passed, 1 warned, 0 failed").ShouldBeTrue();
  }

  public static async Task Throwing_check_counts_as_failed()
  {
    using TestTerminal terminal = new();
    IDevDoctorCheck[] checks = [new ThrowingDoctorCheck()];

    DevDoctorReport report = await DevDoctorRunner.RunAsync(checks, Context, new DevDoctorOptions(), terminal, CancellationToken.None);

    report.ExitCode.ShouldBe(1);
    report.Checks[0].Detail.ShouldContain("InvalidOperationException: boom");
  }

  public static async Task Json_prints_one_report_and_no_table()
  {
    using TestTerminal terminal = new();
    IDevDoctorCheck[] checks =
    [
      new FakeDoctorCheck("sdk-check", "dotnet", DevDoctorCheckResult.Pass("SDK 11.0.100")),
      new FakeDoctorCheck("login-check", "tools", DevDoctorCheckResult.Fail("no login", "gh auth login", DevDoctorFix.NeedsHuman))
    ];

    await DevDoctorRunner.RunAsync(checks, Context, new DevDoctorOptions(Json: true), terminal, CancellationToken.None);

    terminal.OutputContains(DevDoctorRunner.SummaryPrefix).ShouldBeFalse();
    using JsonDocument document = JsonDocument.Parse(terminal.Output);
    JsonElement root = document.RootElement;
    root.GetProperty("passed").GetInt32().ShouldBe(1);
    root.GetProperty("warned").GetInt32().ShouldBe(0);
    root.GetProperty("failed").GetInt32().ShouldBe(1);
    root.GetProperty("exitCode").GetInt32().ShouldBe(1);
    root.GetProperty("error").ValueKind.ShouldBe(JsonValueKind.Null);

    JsonElement[] entries = [.. root.GetProperty("checks").EnumerateArray()];
    entries.Length.ShouldBe(2);
    entries[0].GetProperty("name").GetString().ShouldBe("sdk-check");
    entries[0].GetProperty("area").GetString().ShouldBe("dotnet");
    entries[0].GetProperty("status").GetString().ShouldBe("pass");
    entries[0].GetProperty("detail").GetString().ShouldBe("SDK 11.0.100");
    entries[0].GetProperty("remedy").ValueKind.ShouldBe(JsonValueKind.Null);
    entries[0].GetProperty("fix").GetString().ShouldBe("none");
    entries[1].GetProperty("status").GetString().ShouldBe("fail");
    entries[1].GetProperty("remedy").GetString().ShouldBe("gh auth login");
    entries[1].GetProperty("fix").GetString().ShouldBe("needs-human");
    entries[1].GetProperty("fixAttempted").GetBoolean().ShouldBeFalse();
    entries[1].GetProperty("fixDetail").ValueKind.ShouldBe(JsonValueKind.Null);
  }

  public static async Task Only_runs_the_named_areas()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck dotnet = new("sdk-check", "dotnet", DevDoctorCheckResult.Pass("ok"));
    FakeDoctorCheck tools = new("gh-check", "tools", DevDoctorCheckResult.Fail("no", "fix it"));
    FakeDoctorCheck named = new("cache-check", "cache", DevDoctorCheckResult.Pass("ok"));

    DevDoctorReport report = await DevDoctorRunner.RunAsync
    (
      [dotnet, tools, named],
      Context,
      new DevDoctorOptions(Only: DevDoctorOptions.SplitList("DOTNET, cache-check")),
      terminal,
      CancellationToken.None
    );

    report.ExitCode.ShouldBe(0);
    report.Checks.Select(entry => entry.Name).ShouldBe(["sdk-check", "cache-check"]);
    tools.RunCount.ShouldBe(0);
  }

  public static async Task Skip_leaves_out_the_named_areas()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck dotnet = new("sdk-check", "dotnet", DevDoctorCheckResult.Pass("ok"));
    FakeDoctorCheck tools = new("gh-check", "tools", DevDoctorCheckResult.Fail("no", "fix it"));

    DevDoctorReport report = await DevDoctorRunner.RunAsync
    (
      [dotnet, tools],
      Context,
      new DevDoctorOptions(Skip: DevDoctorOptions.SplitList("tools")),
      terminal,
      CancellationToken.None
    );

    report.ExitCode.ShouldBe(0);
    report.Checks.Select(entry => entry.Name).ShouldBe(["sdk-check"]);
    tools.RunCount.ShouldBe(0);
  }

  public static async Task Unknown_area_is_an_error_and_runs_nothing()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck dotnet = new("sdk-check", "dotnet", DevDoctorCheckResult.Pass("ok"));

    DevDoctorReport report = await DevDoctorRunner.RunAsync
    (
      [dotnet],
      Context,
      new DevDoctorOptions(Only: ["dotnet", "dotnte"]),
      terminal,
      CancellationToken.None
    );

    report.ExitCode.ShouldBe(1);
    report.Error.ShouldNotBeNull();
    report.Error.ShouldContain("dotnte");
    report.Error.ShouldContain("areas: dotnet");
    dotnet.RunCount.ShouldBe(0);
  }

  public static async Task Fix_runs_a_local_fix_and_reports_the_new_status()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck stale = new
    (
      "stale-check",
      "dev-cli",
      DevDoctorCheckResult.Fail("./bin/dev is missing", "dotnet run tools/dev-cli/dev.cs -- self-install", DevDoctorFix.Local),
      DevDoctorCheckResult.Pass("./bin/dev is current")
    );

    DevDoctorReport report = await DevDoctorRunner.RunAsync([stale], Context, new DevDoctorOptions(Fix: true), terminal, CancellationToken.None);

    stale.FixCount.ShouldBe(1);
    stale.RunCount.ShouldBe(2);
    report.ExitCode.ShouldBe(0);
    DevDoctorReportEntry entry = report.Checks[0];
    entry.Status.ShouldBe("pass");
    entry.Detail.ShouldBe("./bin/dev is current");
    entry.Remedy.ShouldBeNull();
    entry.FixAttempted.ShouldBeTrue();
    entry.FixDetail.ShouldBe(FakeDoctorCheck.FixDetail);
    terminal.OutputContains("fixing stale-check").ShouldBeTrue();
    terminal.OutputContains("fix: " + FakeDoctorCheck.FixDetail).ShouldBeTrue();
  }

  public static async Task Fix_does_not_run_a_fix_that_needs_a_human()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck toolchain = new
    (
      "aot-check",
      "dotnet",
      DevDoctorCheckResult.Fail("clang missing", "sudo apt-get install clang zlib1g-dev", DevDoctorFix.NeedsHuman)
    );
    FakeDoctorCheck advice = new("git-check", "tools", DevDoctorCheckResult.Warn("not a work tree", "clone it"));

    DevDoctorReport report = await DevDoctorRunner.RunAsync([toolchain, advice], Context, new DevDoctorOptions(Fix: true), terminal, CancellationToken.None);

    toolchain.FixCount.ShouldBe(0);
    toolchain.RunCount.ShouldBe(1);
    advice.FixCount.ShouldBe(0);
    report.ExitCode.ShouldBe(1);
    report.Checks[0].FixAttempted.ShouldBeFalse();
    report.Checks[0].Remedy.ShouldBe("sudo apt-get install clang zlib1g-dev");
    terminal.OutputContains("remedy: sudo apt-get install clang zlib1g-dev").ShouldBeTrue();
  }

  public static async Task Without_fix_no_fix_runs()
  {
    using TestTerminal terminal = new();
    FakeDoctorCheck stale = new("stale-check", "dev-cli", DevDoctorCheckResult.Warn("old", "./bin/dev self-install", DevDoctorFix.Local));

    DevDoctorReport report = await DevDoctorRunner.RunAsync([stale], Context, new DevDoctorOptions(), terminal, CancellationToken.None);

    stale.FixCount.ShouldBe(0);
    report.Checks[0].Fix.ShouldBe("local");
    terminal.OutputContains("Run dev doctor --fix").ShouldBeTrue();
  }
}

/// <summary>Returns its results in order (the last one repeats) and counts runs and fixes.</summary>
internal sealed class FakeDoctorCheck(string name, string area, params DevDoctorCheckResult[] results) : IDevDoctorCheck
{
  public const string FixDetail = "fake fix ran";

  public string Name => name;

  public string Area => area;

  public int RunCount { get; private set; }

  public int FixCount { get; private set; }

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    DevDoctorCheckResult result = results[Math.Min(RunCount, results.Length - 1)];
    RunCount++;
    return ValueTask.FromResult(result);
  }

  public ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    FixCount++;
    return ValueTask.FromResult(DevDoctorFixOutcome.Done(FixDetail));
  }
}

/// <summary>A check whose RunAsync throws.</summary>
internal sealed class ThrowingDoctorCheck : IDevDoctorCheck
{
  public string Name => "throwing-check";

  public string Area => "tools";

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken) =>
    throw new InvalidOperationException("boom");
}

} // namespace TimeWarp.Nuru.Tests.DevCli
