#!/usr/bin/env -S dotnet --

#region Purpose
// Pins DevAuditRunner, the engine behind `dev audit` (kanban task 600): the empty case,
// one line per check with wall time, a failing check's full message, the summary line,
// and the non-zero exit code.
#endregion

#region Design
// - This test compilation implements no AddRepoChecks, like a repo without repo checks.
// - A failing check does not stop the run: later checks still report.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class DevAuditRunnerTests
{
  private static readonly DevAuditContext DevAuditContext = new(Environment.CurrentDirectory);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevAuditRunnerTests>();

  public static async Task No_checks_prints_nothing_to_run_and_exits_zero()
  {
    using TestTerminal testTerminal = new();

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync([], DevAuditContext, testTerminal, devAuditPassCache: null, CancellationToken.None);

    devAuditSummary.ExitCode.ShouldBe(0);
    devAuditSummary.Passed.ShouldBe(0);
    devAuditSummary.Failed.ShouldBe(0);
    testTerminal.OutputContains(DevAuditRunner.NothingToRunLine).ShouldBeTrue();
  }

  public static async Task Empty_registry_has_no_checks()
  {
    DevAuditChecks.All().Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Passing_checks_print_one_line_each_with_time_and_exit_zero()
  {
    using TestTerminal testTerminal = new();
    IDevAuditCheck[] checks =
    [
      new FakeAuditCheck("first-check", DevAuditCheckResult.Pass()),
      new FakeAuditCheck("second-check", DevAuditCheckResult.Pass())
    ];

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(checks, DevAuditContext, testTerminal, devAuditPassCache: null, CancellationToken.None);

    devAuditSummary.ExitCode.ShouldBe(0);
    devAuditSummary.Passed.ShouldBe(2);
    testTerminal.OutputContains("PASS first-check (").ShouldBeTrue();
    testTerminal.OutputContains("PASS second-check (").ShouldBeTrue();
    testTerminal.OutputContains("ms)").ShouldBeTrue();
    testTerminal.OutputContains("dev audit: 2 passed, 0 failed").ShouldBeTrue();
  }

  public static async Task Failing_check_prints_full_message_and_exits_non_zero()
  {
    using TestTerminal testTerminal = new();
    string message = "deps check failed:\n  TimeWarp.Amuru 1.0 is behind 2.0\n  run: dev deps update";
    FakeAuditCheck afterFakeAuditCheck = new("after-check", DevAuditCheckResult.Pass());
    IDevAuditCheck[] checks =
    [
      new FakeAuditCheck("deps-check", DevAuditCheckResult.Fail(message)),
      afterFakeAuditCheck
    ];

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(checks, DevAuditContext, testTerminal, devAuditPassCache: null, CancellationToken.None);

    devAuditSummary.ExitCode.ShouldBe(1);
    devAuditSummary.Passed.ShouldBe(1);
    devAuditSummary.Failed.ShouldBe(1);
    testTerminal.OutputContains("FAIL deps-check (").ShouldBeTrue();
    testTerminal.OutputContains(message).ShouldBeTrue();
    afterFakeAuditCheck.Ran.ShouldBeTrue();
    testTerminal.OutputContains("PASS after-check (").ShouldBeTrue();
    testTerminal.OutputContains("dev audit: 1 passed, 1 failed").ShouldBeTrue();
  }

  public static async Task Throwing_check_counts_as_failed_with_exception_text()
  {
    using TestTerminal testTerminal = new();
    IDevAuditCheck[] checks = [new ThrowingAuditCheck()];

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(checks, DevAuditContext, testTerminal, devAuditPassCache: null, CancellationToken.None);

    devAuditSummary.ExitCode.ShouldBe(1);
    testTerminal.OutputContains("FAIL throwing-check (").ShouldBeTrue();
    testTerminal.OutputContains("InvalidOperationException: config file missing").ShouldBeTrue();
    testTerminal.OutputContains("dev audit: 0 passed, 1 failed").ShouldBeTrue();
  }

  public static async Task Elapsed_formats_ms_under_a_second_and_seconds_above()
  {
    DevAuditRunner.FormatElapsed(TimeSpan.FromMilliseconds(42)).ShouldBe("42ms");
    DevAuditRunner.FormatElapsed(TimeSpan.FromMilliseconds(2345)).ShouldBe("2.3s");

    await Task.CompletedTask;
  }
}

internal sealed class FakeAuditCheck(string name, DevAuditCheckResult devAuditCheckResult) : IDevAuditCheck
{
  public string Name { get; } = name;

  public bool Ran { get; private set; }

  public ValueTask<DevAuditCheckResult> RunAsync(DevAuditContext context, CancellationToken cancellationToken)
  {
    Ran = true;
    return ValueTask.FromResult(devAuditCheckResult);
  }
}

internal sealed class ThrowingAuditCheck : IDevAuditCheck
{
  public string Name => "throwing-check";

  public ValueTask<DevAuditCheckResult> RunAsync(DevAuditContext context, CancellationToken cancellationToken) =>
    throw new InvalidOperationException("config file missing");
}

}
