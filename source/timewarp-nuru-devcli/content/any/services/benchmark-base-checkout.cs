#region Purpose
// The git half of `dev benchmark run --base <ref>`: resolve the base
// ref, check it out into a temporary detached worktree, read the head revision, and
// remove the worktree afterwards.
#endregion
#region Design
// A linked worktree (`git worktree add --detach`), not a clone: it shares the object
// store, so it is fast and needs no network. It lives under the system temp directory,
// not under the repo, so the base tree's MSBuild never walks up into the head tree's
// Directory.Build.props.
//
// Repo hooks are off for the add (`-c core.hooksPath=<a path with no hooks>`): a
// post-checkout hook (ganda repo attest in Nuru) has nothing to do on a throwaway tree.
//
// The ref is resolved with `rev-parse --verify --end-of-options <ref>^{commit}`, so a
// ref that starts with a dash is not read as an option and a tree or blob is refused.
// The ref is not fetched: pass `origin/master` after a fetch, a tag, or a SHA.
//
// CreateAsync also calls DisposeAsync on failure or cancellation. The first --force
// allows build outputs and the second removes a worktree still locked as initializing
// when cancellation killed git during checkout. Deleting the temp directory and
// pruning are best effort so cleanup does not hide the original error.

// CreateAsync and ReadHeadAsync throw InvalidOperationException when the ref names no commit,
// the worktree cannot be added, or HEAD cannot be resolved. ResolveCommitAsync returns null
// instead of throwing when the ref names no commit.
#endregion

namespace DevCli;

internal sealed class BenchmarkBaseCheckout : IAsyncDisposable
{
  private readonly string RepoRoot;
  private readonly string Container;

  private BenchmarkBaseCheckout(string repoRoot, string container, string root, string commit)
  {
    RepoRoot = repoRoot;
    Container = container;
    Root = root;
    Commit = commit;
  }

  public string Root { get; }

  public string Commit { get; }

  public static async Task<BenchmarkBaseCheckout> CreateAsync(string repoRoot, string gitRef, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    ArgumentException.ThrowIfNullOrWhiteSpace(gitRef);

    string commit = await ResolveCommitAsync(repoRoot, gitRef, cancellationToken).ConfigureAwait(false)
      ?? throw new InvalidOperationException
      (
        $"--base '{gitRef}' does not name a commit in {repoRoot}. Pass a branch, tag or SHA; fetch a remote ref first."
      );

    DirectoryInfo containerDirectoryInfo = Directory.CreateTempSubdirectory("dev-benchmark-base-");
    string root = Path.Combine(containerDirectoryInfo.FullName, "tree");
    string noHooks = Path.Combine(containerDirectoryInfo.FullName, "no-hooks");

    BenchmarkBaseCheckout benchmarkBaseCheckout = new(repoRoot, containerDirectoryInfo.FullName, root, commit);
    try
    {
      CommandOutput addCommandOutput = await Shell.Builder("git")
        .WithArguments("-c", $"core.hooksPath={noHooks}", "worktree", "add", "--detach", root, commit)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (addCommandOutput.ExitCode != 0)
      {
        throw new InvalidOperationException($"git worktree add for base {commit} failed: {addCommandOutput.Stderr.Trim()}");
      }

      return benchmarkBaseCheckout;
    }
    catch
    {
      await benchmarkBaseCheckout.DisposeAsync().ConfigureAwait(false);
      throw;
    }
  }

  public static async Task<string?> ResolveCommitAsync(string repoRoot, string gitRef, CancellationToken cancellationToken)
  {
    CommandOutput revParseCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", "--verify", "--quiet", "--end-of-options", $"{gitRef}^{{commit}}")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);

    string sha = revParseCommandOutput.Stdout.Trim();
    return revParseCommandOutput.ExitCode == 0 && sha.Length > 0 ? sha : null;
  }

  public static async Task<DevBenchmarkRevision> ReadHeadAsync(string repoRoot, CancellationToken cancellationToken)
  {
    string commit = await ResolveCommitAsync(repoRoot, "HEAD", cancellationToken).ConfigureAwait(false)
      ?? throw new InvalidOperationException($"Could not resolve HEAD in {repoRoot}.");

    CommandOutput statusCommandOutput = await Shell.Builder("git")
      .WithArguments("status", "--porcelain")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);

    return new DevBenchmarkRevision("HEAD", commit, Dirty: statusCommandOutput.ExitCode != 0 || statusCommandOutput.Stdout.Trim().Length > 0);
  }

  public async ValueTask DisposeAsync()
  {
    try
    {
      await Shell.Builder("git")
        .WithArguments("worktree", "remove", "--force", "--force", Root)
        .WithWorkingDirectory(RepoRoot)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None)
        .ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
    {
    }

    DeleteDirectory(Container);

    try
    {
      await Shell.Builder("git")
        .WithArguments("worktree", "prune")
        .WithWorkingDirectory(RepoRoot)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None)
        .ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
    {
    }
  }

  private static void DeleteDirectory(string path)
  {
    try
    {
      if (Directory.Exists(path))
      {
        Directory.Delete(path, recursive: true);
      }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
    }
  }
}
