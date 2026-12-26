#region Purpose
// Compile the documented release workflow with consumer analyzers without publishing packages.
#endregion

namespace DevCli;

internal static class ReleaseWorkflow
{
  internal static Task RunAsync(
    ITerminal terminal,
    NuGetVersionService nuGetVersionService,
    IRepoConfigService repoConfigService,
    IPackableProjectService packableProjectService,
    string packageSource,
    Func<IReadOnlyList<PackableProject>, string, Task> notifySiteAsync,
    string repoRoot,
    string? apiKey,
    string? cliAttestationMode)
  {
    ReleasePipeline releasePipeline = new(terminal, nuGetVersionService, repoConfigService,
      packableProjectService, feed: packageSource, notifyAsync: notifySiteAsync);
    return releasePipeline.RunAsync(repoRoot, apiKey, cliAttestationMode);
  }
}
