#region Purpose
// Abstraction for reading per-repo dev-cli configuration from .tools/devcli/dev.jsonc or the
// legacy .timewarp/dev.jsonc (DevCliConfigLocator, kanban task 630-002).
#endregion

namespace DevCli;

internal interface IRepoConfigService
{
  ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default);
}