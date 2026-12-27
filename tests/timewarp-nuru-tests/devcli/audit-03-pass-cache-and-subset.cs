#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the `dev audit` additions of kanban task 601 in DevAuditRunner and DevAuditChecks:
// the context reaches every check, the pass cache skips a run whose inputs already passed,
// --force runs anyway, a pass is recorded only when every check passed, a throwing cache
// never skips, and a named subset of checks runs in process without the cache.
#endregion

#region Design
// - A pass is recorded so the next run on the same inputs skips.
// - This test compilation implements neither AddRepoChecks nor ConfigurePassCache, like a repo that opts out of each.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class DevAuditPassCacheAndSubsetTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevAuditPassCacheAndSubsetTests>();

  public static async Task Context_reaches_every_check()
  {
    using TestTerminal testTerminal = new();
    DevAuditContext devAuditContext = new("/repo", Force: true, Verbose: true);
    ContextCheck firstContextCheck = new("first", DevAuditCheckResult.Pass());
    ContextCheck secondContextCheck = new("second", DevAuditCheckResult.Pass());

    await DevAuditRunner.RunAsync([firstContextCheck, secondContextCheck], devAuditContext, testTerminal, devAuditPassCache: null, CancellationToken.None);

    firstContextCheck.SeenDevAuditContext.ShouldBe(devAuditContext);
    secondContextCheck.SeenDevAuditContext.ShouldBe(devAuditContext);
    secondContextCheck.SeenDevAuditContext!.Force.ShouldBeTrue();
    secondContextCheck.SeenDevAuditContext.Verbose.ShouldBeTrue();
  }

  public static async Task Recorded_pass_skips_every_check()
  {
    using TestTerminal testTerminal = new();
    MemoryPassCache memoryPassCache = new("abcdef0123456789");
    memoryPassCache.RecordPass(new DevAuditContext("/repo"), "abcdef0123456789");
    ContextCheck contextCheck = new("only", DevAuditCheckResult.Pass());

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      [contextCheck], new DevAuditContext("/repo"), testTerminal, memoryPassCache, CancellationToken.None);

    devAuditSummary.Skipped.ShouldBeTrue();
    devAuditSummary.ExitCode.ShouldBe(0);
    contextCheck.SeenDevAuditContext.ShouldBeNull();
    testTerminal.OutputContains($"{DevAuditRunner.SkippedLine} (abcdef012345)").ShouldBeTrue();
    testTerminal.OutputContains("--force runs every check").ShouldBeTrue();
  }

  public static async Task Force_runs_every_check_despite_a_recorded_pass()
  {
    using TestTerminal testTerminal = new();
    MemoryPassCache memoryPassCache = new("key-1");
    memoryPassCache.RecordPass(new DevAuditContext("/repo"), "key-1");
    ContextCheck contextCheck = new("only", DevAuditCheckResult.Pass());

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      [contextCheck], new DevAuditContext("/repo", Force: true), testTerminal, memoryPassCache, CancellationToken.None);

    devAuditSummary.Skipped.ShouldBeFalse();
    devAuditSummary.Passed.ShouldBe(1);
    contextCheck.SeenDevAuditContext.ShouldNotBeNull();
    testTerminal.OutputContains(DevAuditRunner.SkippedLine).ShouldBeFalse();
  }

  public static async Task All_passing_run_records_the_key()
  {
    using TestTerminal testTerminal = new();
    MemoryPassCache memoryPassCache = new("key-2");

    await DevAuditRunner.RunAsync(
      [new ContextCheck("a", DevAuditCheckResult.Pass()), new ContextCheck("b", DevAuditCheckResult.Pass())],
      new DevAuditContext("/repo"), testTerminal, memoryPassCache, CancellationToken.None);

    memoryPassCache.Recorded.ShouldBe("key-2");

    using TestTerminal againTestTerminal = new();
    DevAuditSummary secondDevAuditSummary = await DevAuditRunner.RunAsync(
      [new ContextCheck("a", DevAuditCheckResult.Pass())], new DevAuditContext("/repo"), againTestTerminal, memoryPassCache, CancellationToken.None);
    secondDevAuditSummary.Skipped.ShouldBeTrue();
  }

  public static async Task Failed_run_records_nothing()
  {
    using TestTerminal testTerminal = new();
    MemoryPassCache memoryPassCache = new("key-3");

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      [new ContextCheck("a", DevAuditCheckResult.Pass()), new ContextCheck("b", DevAuditCheckResult.Fail("broken"))],
      new DevAuditContext("/repo"), testTerminal, memoryPassCache, CancellationToken.None);

    devAuditSummary.ExitCode.ShouldBe(1);
    memoryPassCache.Recorded.ShouldBeNull();
  }

  public static async Task Forced_failed_run_keeps_the_earlier_pass_untouched()
  {
    using TestTerminal testTerminal = new();
    MemoryPassCache memoryPassCache = new("key-4");
    memoryPassCache.RecordPass(new DevAuditContext("/repo"), "older-key");

    await DevAuditRunner.RunAsync(
      [new ContextCheck("b", DevAuditCheckResult.Fail("broken"))],
      new DevAuditContext("/repo", Force: true), testTerminal, memoryPassCache, CancellationToken.None);

    memoryPassCache.Recorded.ShouldBe("older-key");
  }

  public static async Task No_key_runs_every_check_and_records_nothing()
  {
    using TestTerminal testTerminal = new();
    MemoryPassCache memoryPassCache = new(key: null);
    ContextCheck contextCheck = new("only", DevAuditCheckResult.Pass());

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      [contextCheck], new DevAuditContext("/repo"), testTerminal, memoryPassCache, CancellationToken.None);

    devAuditSummary.Passed.ShouldBe(1);
    contextCheck.SeenDevAuditContext.ShouldNotBeNull();
    memoryPassCache.Recorded.ShouldBeNull();
  }

  public static async Task Throwing_cache_runs_every_check_and_says_so_when_verbose()
  {
    using TestTerminal testTerminal = new();
    ContextCheck contextCheck = new("only", DevAuditCheckResult.Pass());

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      [contextCheck], new DevAuditContext("/repo", Verbose: true), testTerminal, new ThrowingPassCache(), CancellationToken.None);

    devAuditSummary.Passed.ShouldBe(1);
    contextCheck.SeenDevAuditContext.ShouldNotBeNull();
    testTerminal.OutputContains("pass cache unavailable").ShouldBeTrue();
    testTerminal.OutputContains("IOException: git missing").ShouldBeTrue();
  }

  public static async Task Empty_check_list_never_reads_the_cache()
  {
    using TestTerminal testTerminal = new();
    ThrowingPassCache throwingPassCache = new();

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      [], new DevAuditContext("/repo"), testTerminal, throwingPassCache, CancellationToken.None);

    devAuditSummary.ExitCode.ShouldBe(0);
    throwingPassCache.Asked.ShouldBeFalse();
    testTerminal.OutputContains(DevAuditRunner.NothingToRunLine).ShouldBeTrue();
  }

  public static async Task Select_returns_named_checks_in_registry_order()
  {
    IDevAuditCheck[] registry =
    [
      new ContextCheck("deps-check", DevAuditCheckResult.Pass()),
      new ContextCheck("skills-compile", DevAuditCheckResult.Pass()),
      new ContextCheck("pair-test", DevAuditCheckResult.Pass())
    ];

    IReadOnlyList<IDevAuditCheck> subset = DevAuditChecks.Select(registry, ["pair-test", "deps-check"]);

    subset.Select(devAuditCheck => devAuditCheck.Name).ShouldBe(["deps-check", "pair-test"]);
    await Task.CompletedTask;
  }

  public static async Task Select_throws_on_an_unknown_name()
  {
    IDevAuditCheck[] registry = [new ContextCheck("deps-check", DevAuditCheckResult.Pass())];

    ArgumentException argumentException = Should.Throw<ArgumentException>(
      () => DevAuditChecks.Select(registry, ["deps-chek"]));

    argumentException.Message.ShouldContain("no check named deps-chek");
    argumentException.Message.ShouldContain("registered: deps-check");
    await Task.CompletedTask;
  }

  public static async Task Named_on_an_empty_registry_throws()
  {
    Should.Throw<ArgumentException>(() => DevAuditChecks.Named("deps-check"))
      .Message.ShouldContain("registered: none");
    DevAuditChecks.Named().Count.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Subset_runs_in_process_without_the_cache()
  {
    using TestTerminal testTerminal = new();
    ContextCheck depsContextCheck = new("deps-check", DevAuditCheckResult.Pass());
    ContextCheck pairContextCheck = new("pair-test", DevAuditCheckResult.Pass());
    IReadOnlyList<IDevAuditCheck> subset = DevAuditChecks.Select([depsContextCheck, pairContextCheck], ["deps-check"]);

    DevAuditSummary devAuditSummary = await DevAuditRunner.RunAsync(
      subset, new DevAuditContext("/repo"), testTerminal, devAuditPassCache: null, CancellationToken.None);

    devAuditSummary.Passed.ShouldBe(1);
    depsContextCheck.SeenDevAuditContext.ShouldNotBeNull();
    pairContextCheck.SeenDevAuditContext.ShouldBeNull();
    testTerminal.OutputContains("dev audit: 1 passed, 0 failed").ShouldBeTrue();
  }

  public static async Task Empty_registry_sets_no_pass_cache()
  {
    DevAuditChecks.PassCache().ShouldBeNull();
    await Task.CompletedTask;
  }

  private sealed class ContextCheck(string name, DevAuditCheckResult devAuditCheckResult) : IDevAuditCheck
  {
    public string Name { get; } = name;

    public DevAuditContext? SeenDevAuditContext { get; private set; }

    public ValueTask<DevAuditCheckResult> RunAsync(DevAuditContext context, CancellationToken cancellationToken)
    {
      SeenDevAuditContext = context;
      return ValueTask.FromResult(devAuditCheckResult);
    }
  }

  private sealed class MemoryPassCache(string? key) : IDevAuditPassCache
  {
    public string? Recorded { get; private set; }

    public ValueTask<string?> KeyAsync(DevAuditContext context, CancellationToken cancellationToken) =>
      ValueTask.FromResult(key);

    public bool HasPass(DevAuditContext context, string key) =>
      string.Equals(Recorded, key, StringComparison.Ordinal);

    public void RecordPass(DevAuditContext context, string key) => Recorded = key;
  }

  private sealed class ThrowingPassCache : IDevAuditPassCache
  {
    public bool Asked { get; private set; }

    public ValueTask<string?> KeyAsync(DevAuditContext context, CancellationToken cancellationToken)
    {
      Asked = true;
      throw new IOException("git missing");
    }

    public bool HasPass(DevAuditContext context, string key) => throw new InvalidOperationException("not reached");

    public void RecordPass(DevAuditContext context, string key) => throw new InvalidOperationException("not reached");
  }
}

}
