#region Purpose
// Implements the `index rebuild` command: re-reads the capabilities of one or all CLIs and refreshes the
// index.
#endregion

#region Design
// Rebuild re-runs the executable that was indexed (the stored CliPath), not the capabilities name:
// the name comes from WithName or the assembly name and need not resolve to anything.
// --cli accepts a file or a PATH name and is stored as an absolute path so --all can run it again.
// A CLI that fails to index is counted and skipped so one broken executable does not stop a rebuild
// of the rest. With neither --cli nor --all the command prints an error and does nothing.
#endregion

namespace TimeWarp.Nuru.Search.Endpoints;

[NuruRoute("rebuild", Description = "Rebuild the search index for one or more CLIs")]
public sealed class IndexRebuildCommand : IndexGroup, ICommand<Unit>
{
  [Option("--cli", Description = "Path to, or PATH name of, the CLI executable to index")]
  public string? Cli { get; set; }

  [Option("--all", Description = "Rebuild all currently indexed CLIs")]
  public bool All { get; set; }

  public sealed class Handler(
    SearchIndex searchIndex,
    CapabilitiesClient capabilitiesClient,
    ITerminal terminal) : IRequestHandler<IndexRebuildCommand, Unit>
  {
    public async ValueTask<Unit> Handle(IndexRebuildCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);

      if (string.IsNullOrEmpty(command.Cli) && !command.All)
      {
        NuruCallContext.CurrentExitCode = 1;
        await terminal.WriteErrorLineAsync("Error: Specify --cli <path> or --all").ConfigureAwait(false);
        return default;
      }

      if (command.All)
      {
        await RebuildAllAsync(cancellationToken).ConfigureAwait(false);
      }
      else
      {
        await RebuildSingleAsync(command, cancellationToken).ConfigureAwait(false);
      }

      return default;
    }

    private async Task RebuildAllAsync(CancellationToken cancellationToken)
    {
      IReadOnlyList<CliInfo> existingClis = await searchIndex.ListClisAsync(cancellationToken).ConfigureAwait(false);

      if (existingClis.Count == 0)
      {
        await terminal.WriteLineAsync("No CLIs currently indexed. Use --cli <path> to index a new CLI.").ConfigureAwait(false);
        return;
      }

      await terminal.WriteLineAsync($"Rebuilding index for {existingClis.Count} CLI(s)...").ConfigureAwait(false);

      int successCount = 0;
      int failCount = 0;

      foreach (CliInfo cliInfo in existingClis)
      {
        string? cliPath = ResolveCliPath(cliInfo.CliPath ?? cliInfo.Name);
        bool success = cliPath is not null && await TryIndexCliAsync(cliPath, cancellationToken).ConfigureAwait(false);

        if (success)
        {
          successCount++;
        }
        else
        {
          failCount++;
          NuruCallContext.CurrentExitCode = 1;
          await terminal.WriteErrorLineAsync($"Error: Failed to index CLI: {cliInfo.Name}").ConfigureAwait(false);
        }
      }

      await terminal.WriteLineAsync($"Rebuild complete: {successCount} succeeded, {failCount} failed.").ConfigureAwait(false);
    }

    private async Task RebuildSingleAsync(IndexRebuildCommand indexRebuildCommand, CancellationToken cancellationToken)
    {
      string? cliPath = ResolveCliPath(indexRebuildCommand.Cli!);

      if (cliPath is null)
      {
        NuruCallContext.CurrentExitCode = 1;
        await terminal.WriteErrorLineAsync($"Error: CLI not found: {indexRebuildCommand.Cli}").ConfigureAwait(false);
        return;
      }

      await terminal.WriteLineAsync($"Indexing CLI: {cliPath}").ConfigureAwait(false);

      bool success = await TryIndexCliAsync(cliPath, cancellationToken).ConfigureAwait(false);

      if (success)
      {
        await terminal.WriteLineAsync("Index complete.").ConfigureAwait(false);
      }
      else
      {
        NuruCallContext.CurrentExitCode = 1;
        await terminal.WriteErrorLineAsync("Error: Failed to index CLI. Check that it supports --capabilities.").ConfigureAwait(false);
      }
    }

    private static string? ResolveCliPath(string cli)
    {
      if (File.Exists(cli))
      {
        return Path.GetFullPath(cli);
      }

      return PathResolver.ResolveExecutable(cli);
    }

    private async Task<bool> TryIndexCliAsync(string cliPath, CancellationToken cancellationToken)
    {
      CliCapabilities? cliCapabilities = await capabilitiesClient.GetCapabilitiesAsync(cliPath, cancellationToken).ConfigureAwait(false);

      if (cliCapabilities is null)
      {
        return false;
      }

      await searchIndex.IndexCliAsync(
        cliCapabilities.Name,
        cliCapabilities.Version,
        cliCapabilities.RawJson,
        cliCapabilities.Endpoints,
        cliPath,
        cancellationToken).ConfigureAwait(false);

      return true;
    }
  }
}
