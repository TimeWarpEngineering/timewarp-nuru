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

[TestTag("DevCli")]
public class DevDoctorRunnerTests
{
  private static readonly DevDoctorContext DevDoctorContext = new(Environment.CurrentDirectory);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevDoctorRunnerTests>();

  public static async Task Failed_check_exits_one()
  {
    using TestTerminal testTerminal = new();
    FakeDoctorCheck afterFakeDoctorCheck = new("after-check", "tools", DevDoctorCheckResult.Pass("fine"));
    IDevDoctorCheck[] checks =
    [
      new FakeDoctorCheck("broken-check", "tools", DevDoctorCheckResult.Fail("gh is not on PATH", "install gh", DevDoctorFix.NeedsHuman)),
      afterFakeDoctorCheck
    ];

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync(checks, DevDoctorContext, new DevDoctorOptions(), testTerminal, CancellationToken.None);

    devDoctorReport.ExitCode.ShouldBe(1);
    devDoctorReport.Failed.ShouldBe(1);
    devDoctorReport.Passed.ShouldBe(1);
    afterFakeDoctorCheck.RunCount.ShouldBe(1);
    testTerminal.OutputContains("FAIL").ShouldBeTrue();
    testTerminal.OutputContains("gh is not on PATH").ShouldBeTrue();
    testTerminal.OutputContains("remedy: install gh").ShouldBeTrue();
    testTerminal.OutputContains("run it yourself; --fix does not").ShouldBeTrue();
    testTerminal.OutputContains("dev doctor: 1 passed, 0 warned, 1 failed").ShouldBeTrue();
  }

  public static async Task Warnings_only_exit_zero()
  {
    using TestTerminal testTerminal = new();
    IDevDoctorCheck[] checks =
    [
      new FakeDoctorCheck("stale-check", "dev-cli", DevDoctorCheckResult.Warn("./bin/dev is older", "./bin/dev self-install", DevDoctorFix.Local)),
      new FakeDoctorCheck("fine-check", "tools", DevDoctorCheckResult.Pass("fine"))
    ];

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync(checks, DevDoctorContext, new DevDoctorOptions(), testTerminal, CancellationToken.None);

    devDoctorReport.ExitCode.ShouldBe(0);
    devDoctorReport.Warned.ShouldBe(1);
    testTerminal.OutputContains("WARN").ShouldBeTrue();
    testTerminal.OutputContains("dev doctor --fix runs this").ShouldBeTrue();
    testTerminal.OutputContains("dev doctor: 1 passed, 1 warned, 0 failed").ShouldBeTrue();
  }

  public static async Task Throwing_check_counts_as_failed()
  {
    using TestTerminal testTerminal = new();
    IDevDoctorCheck[] checks = [new ThrowingDoctorCheck()];

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync(checks, DevDoctorContext, new DevDoctorOptions(), testTerminal, CancellationToken.None);

    devDoctorReport.ExitCode.ShouldBe(1);
    devDoctorReport.Checks[0].Detail.ShouldContain("InvalidOperationException: boom");
  }

  public static async Task Json_prints_one_report_and_no_table()
  {
    using TestTerminal testTerminal = new();
    IDevDoctorCheck[] checks =
    [
      new FakeDoctorCheck("sdk-check", "dotnet", DevDoctorCheckResult.Pass("SDK 11.0.100")),
      new FakeDoctorCheck("login-check", "tools", DevDoctorCheckResult.Fail("no login", "gh auth login", DevDoctorFix.NeedsHuman))
    ];

    await DevDoctorRunner.RunAsync(checks, DevDoctorContext, new DevDoctorOptions(Json: true), testTerminal, CancellationToken.None);

    testTerminal.OutputContains(DevDoctorRunner.SummaryPrefix).ShouldBeFalse();
    using JsonDocument jsonDocument = JsonDocument.Parse(testTerminal.Output);
    JsonElement root = jsonDocument.RootElement;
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
    using TestTerminal testTerminal = new();
    FakeDoctorCheck dotnetFakeDoctorCheck = new("sdk-check", "dotnet", DevDoctorCheckResult.Pass("ok"));
    FakeDoctorCheck toolsFakeDoctorCheck = new("gh-check", "tools", DevDoctorCheckResult.Fail("no", "fix it"));
    FakeDoctorCheck namedFakeDoctorCheck = new("cache-check", "cache", DevDoctorCheckResult.Pass("ok"));

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync
    (
      [dotnetFakeDoctorCheck, toolsFakeDoctorCheck, namedFakeDoctorCheck],
      DevDoctorContext,
      new DevDoctorOptions(Only: DevDoctorOptions.SplitList("DOTNET, cache-check")),
      testTerminal,
      CancellationToken.None
    );

    devDoctorReport.ExitCode.ShouldBe(0);
    devDoctorReport.Checks.Select(entry => entry.Name).ShouldBe(["sdk-check", "cache-check"]);
    toolsFakeDoctorCheck.RunCount.ShouldBe(0);
  }

  public static async Task Skip_leaves_out_the_named_areas()
  {
    using TestTerminal testTerminal = new();
    FakeDoctorCheck dotnetFakeDoctorCheck = new("sdk-check", "dotnet", DevDoctorCheckResult.Pass("ok"));
    FakeDoctorCheck toolsFakeDoctorCheck = new("gh-check", "tools", DevDoctorCheckResult.Fail("no", "fix it"));

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync
    (
      [dotnetFakeDoctorCheck, toolsFakeDoctorCheck],
      DevDoctorContext,
      new DevDoctorOptions(Skip: DevDoctorOptions.SplitList("tools")),
      testTerminal,
      CancellationToken.None
    );

    devDoctorReport.ExitCode.ShouldBe(0);
    devDoctorReport.Checks.Select(entry => entry.Name).ShouldBe(["sdk-check"]);
    toolsFakeDoctorCheck.RunCount.ShouldBe(0);
  }

  public static async Task Unknown_area_is_an_error_and_runs_nothing()
  {
    using TestTerminal testTerminal = new();
    FakeDoctorCheck dotnetFakeDoctorCheck = new("sdk-check", "dotnet", DevDoctorCheckResult.Pass("ok"));

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync
    (
      [dotnetFakeDoctorCheck],
      DevDoctorContext,
      new DevDoctorOptions(Only: ["dotnet", "dotnte"]),
      testTerminal,
      CancellationToken.None
    );

    devDoctorReport.ExitCode.ShouldBe(1);
    devDoctorReport.Error.ShouldNotBeNull();
    devDoctorReport.Error.ShouldContain("dotnte");
    devDoctorReport.Error.ShouldContain("areas: dotnet");
    dotnetFakeDoctorCheck.RunCount.ShouldBe(0);
  }

  public static async Task Fix_runs_a_local_fix_and_reports_the_new_status()
  {
    using TestTerminal testTerminal = new();
    FakeDoctorCheck staleFakeDoctorCheck = new
    (
      "stale-check",
      "dev-cli",
      DevDoctorCheckResult.Fail("./bin/dev is missing", "dotnet run tools/dev-cli/dev.cs -- self-install", DevDoctorFix.Local),
      DevDoctorCheckResult.Pass("./bin/dev is current")
    );

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync([staleFakeDoctorCheck], DevDoctorContext, new DevDoctorOptions(Fix: true), testTerminal, CancellationToken.None);

    staleFakeDoctorCheck.FixCount.ShouldBe(1);
    staleFakeDoctorCheck.RunCount.ShouldBe(2);
    devDoctorReport.ExitCode.ShouldBe(0);
    DevDoctorReportEntry devDoctorReportEntry = devDoctorReport.Checks[0];
    devDoctorReportEntry.Status.ShouldBe("pass");
    devDoctorReportEntry.Detail.ShouldBe("./bin/dev is current");
    devDoctorReportEntry.Remedy.ShouldBeNull();
    devDoctorReportEntry.FixAttempted.ShouldBeTrue();
    devDoctorReportEntry.FixDetail.ShouldBe(FakeDoctorCheck.FixDetail);
    testTerminal.OutputContains("fixing stale-check").ShouldBeTrue();
    testTerminal.OutputContains("fix: " + FakeDoctorCheck.FixDetail).ShouldBeTrue();
  }

  public static async Task Fix_does_not_run_a_fix_that_needs_a_human()
  {
    using TestTerminal testTerminal = new();
    FakeDoctorCheck toolchainFakeDoctorCheck = new
    (
      "aot-check",
      "dotnet",
      DevDoctorCheckResult.Fail("clang missing", "sudo apt-get install clang zlib1g-dev", DevDoctorFix.NeedsHuman)
    );
    FakeDoctorCheck adviceFakeDoctorCheck = new("git-check", "tools", DevDoctorCheckResult.Warn("not a work tree", "clone it"));

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync([toolchainFakeDoctorCheck, adviceFakeDoctorCheck], DevDoctorContext, new DevDoctorOptions(Fix: true), testTerminal, CancellationToken.None);

    toolchainFakeDoctorCheck.FixCount.ShouldBe(0);
    toolchainFakeDoctorCheck.RunCount.ShouldBe(1);
    adviceFakeDoctorCheck.FixCount.ShouldBe(0);
    devDoctorReport.ExitCode.ShouldBe(1);
    devDoctorReport.Checks[0].FixAttempted.ShouldBeFalse();
    devDoctorReport.Checks[0].Remedy.ShouldBe("sudo apt-get install clang zlib1g-dev");
    testTerminal.OutputContains("remedy: sudo apt-get install clang zlib1g-dev").ShouldBeTrue();
  }

  public static async Task Without_fix_no_fix_runs()
  {
    using TestTerminal testTerminal = new();
    FakeDoctorCheck staleFakeDoctorCheck = new("stale-check", "dev-cli", DevDoctorCheckResult.Warn("old", "./bin/dev self-install", DevDoctorFix.Local));

    DevDoctorReport devDoctorReport = await DevDoctorRunner.RunAsync([staleFakeDoctorCheck], DevDoctorContext, new DevDoctorOptions(), testTerminal, CancellationToken.None);

    staleFakeDoctorCheck.FixCount.ShouldBe(0);
    devDoctorReport.Checks[0].Fix.ShouldBe("local");
    testTerminal.OutputContains("Run dev doctor --fix").ShouldBeTrue();
  }
}

internal sealed class FakeDoctorCheck(string name, string area, params DevDoctorCheckResult[] results) : IDevDoctorCheck
{
  public const string FixDetail = "fake fix ran";

  public string Name => name;

  public string Area => area;

  public int RunCount { get; private set; }

  public int FixCount { get; private set; }

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    DevDoctorCheckResult devDoctorCheckResult = results[Math.Min(RunCount, results.Length - 1)];
    RunCount++;
    return ValueTask.FromResult(devDoctorCheckResult);
  }

  public ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    FixCount++;
    return ValueTask.FromResult(DevDoctorFixOutcome.Done(FixDetail));
  }
}

internal sealed class ThrowingDoctorCheck : IDevDoctorCheck
{
  public string Name => "throwing-check";

  public string Area => "tools";

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken) =>
    throw new InvalidOperationException("boom");
}

}
