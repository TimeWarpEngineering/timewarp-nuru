#!/usr/bin/env -S dotnet --

#region Purpose
// Pins BenchmarkBaseCheckout, the git half of `dev benchmark run --base` (kanban task 578),
// against a throwaway repository: the base ref checks out into a temporary detached
// worktree with the base content, the worktree is gone after dispose, a ref that names no
// commit is refused, and the head revision reports uncommitted changes.
#endregion

#region Design
// - A ref that starts with a dash is treated as a ref, not an option.
// - git writes read-only object files; the cleanup clears that attribute because Windows refuses to delete them.
// - A slow smudge filter signals from inside checkout while git still holds the initialization lock.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class BenchmarkBaseCheckoutTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BenchmarkBaseCheckoutTests>();

  public static async Task Base_ref_checks_out_base_content_and_dispose_removes_it()
  {
    string repo = await CreateFixtureAsync();
    try
    {
      string baseCommit = await GitAsync(repo, "rev-parse", "HEAD~1");
      string checkoutRoot;

      await using (BenchmarkBaseCheckout benchmarkBaseCheckout = await BenchmarkBaseCheckout.CreateAsync(repo, "HEAD~1", CancellationToken.None))
      {
        checkoutRoot = benchmarkBaseCheckout.Root;
        benchmarkBaseCheckout.Commit.ShouldBe(baseCommit);
        (await File.ReadAllTextAsync(Path.Combine(benchmarkBaseCheckout.Root, "value.txt"))).ShouldBe("base");
        (await File.ReadAllTextAsync(Path.Combine(repo, "value.txt"))).ShouldBe("head");
      }

      Directory.Exists(checkoutRoot).ShouldBeFalse();
      (await GitAsync(repo, "worktree", "list")).ShouldNotContain(checkoutRoot);
    }
    finally
    {
      DeleteFixture(repo);
    }
  }

  public static async Task Cancellation_during_checkout_removes_the_locked_worktree()
  {
    string repo = await CreateFixtureAsync();
    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(15));
    try
    {
      string originalWorktrees = await GitAsync(repo, "worktree", "list", "--porcelain");
      await File.WriteAllTextAsync(Path.Combine(repo, ".git", "info", "attributes"), "value.txt filter=slow\n");
      await GitAsync(repo, "config", "filter.slow.smudge", "touch \"$(git rev-parse --git-common-dir)/checking-out\" && sleep 30 && cat");
      Task<BenchmarkBaseCheckout> checkoutTask = BenchmarkBaseCheckout.CreateAsync(repo, "HEAD", cancellationTokenSource.Token);
      string registration = Path.Combine(repo, ".git", "worktrees", "tree");
      string gitDir = Path.Combine(registration, "gitdir");
      while (!File.Exists(Path.Combine(repo, ".git", "checking-out")))
      {
        await Task.Delay(20, cancellationTokenSource.Token);
      }

      string root = Path.GetDirectoryName((await File.ReadAllTextAsync(gitDir)).Trim())!;
      File.Exists(Path.Combine(registration, "locked")).ShouldBeTrue();
      await cancellationTokenSource.CancelAsync();
      await Should.ThrowAsync<OperationCanceledException>(async () => await checkoutTask);
      Directory.Exists(Path.GetDirectoryName(root)).ShouldBeFalse();
      (await GitAsync(repo, "worktree", "list", "--porcelain")).ShouldBe(originalWorktrees);
    }
    finally
    {
      DeleteFixture(repo);
    }
  }

  public static async Task A_ref_that_names_no_commit_is_refused()
  {
    string repo = await CreateFixtureAsync();
    try
    {
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
      (
        async () => await BenchmarkBaseCheckout.CreateAsync(repo, "no-such-ref", CancellationToken.None)
      );
      invalidOperationException.Message.ShouldContain("--base 'no-such-ref' does not name a commit");

      (await BenchmarkBaseCheckout.ResolveCommitAsync(repo, "--all", CancellationToken.None)).ShouldBeNull();
    }
    finally
    {
      DeleteFixture(repo);
    }
  }

  public static async Task Head_revision_reports_commit_and_dirty_state()
  {
    string repo = await CreateFixtureAsync();
    try
    {
      string headCommit = await GitAsync(repo, "rev-parse", "HEAD");

      DevBenchmarkRevision cleanDevBenchmarkRevision = await BenchmarkBaseCheckout.ReadHeadAsync(repo, CancellationToken.None);
      cleanDevBenchmarkRevision.Ref.ShouldBe("HEAD");
      cleanDevBenchmarkRevision.Commit.ShouldBe(headCommit);
      cleanDevBenchmarkRevision.Dirty.ShouldBeFalse();

      await File.WriteAllTextAsync(Path.Combine(repo, "value.txt"), "edited");
      DevBenchmarkRevision dirtyDevBenchmarkRevision = await BenchmarkBaseCheckout.ReadHeadAsync(repo, CancellationToken.None);
      dirtyDevBenchmarkRevision.Dirty.ShouldBeTrue();
    }
    finally
    {
      DeleteFixture(repo);
    }
  }

  private static async Task<string> CreateFixtureAsync()
  {
    string repo = Directory.CreateTempSubdirectory("benchmark-checkout-fixture-").FullName;
    await GitAsync(repo, "init", "--quiet");
    await File.WriteAllTextAsync(Path.Combine(repo, "value.txt"), "base");
    await GitAsync(repo, "add", "value.txt");
    await GitAsync(repo, "commit", "--quiet", "--no-verify", "-m", "base");
    await File.WriteAllTextAsync(Path.Combine(repo, "value.txt"), "head");
    await GitAsync(repo, "commit", "--quiet", "--no-verify", "-am", "head");
    return repo;
  }

  private static async Task<string> GitAsync(string repo, params string[] arguments)
  {
    CommandOutput commandOutput = await Shell.Builder("git")
      .WithArguments(["-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false", .. arguments])
      .WithWorkingDirectory(repo)
      .WithNoValidation()
      .CaptureAsync(CancellationToken.None);
    commandOutput.ExitCode.ShouldBe(0, $"git {string.Join(' ', arguments)}: {commandOutput.Stderr}");
    return commandOutput.Stdout.Trim();
  }

  private static void DeleteFixture(string repo)
  {
    if (!Directory.Exists(repo))
    {
      return;
    }

    foreach (string file in Directory.EnumerateFiles(repo, "*", SearchOption.AllDirectories))
    {
      File.SetAttributes(file, FileAttributes.Normal);
    }

    Directory.Delete(repo, recursive: true);
  }
}

}
