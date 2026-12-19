#region Purpose
// Abstraction for reading per-repo dev-cli configuration from .tools/timewarp/dev-cli/dev.jsonc,
// the pilot .tools/devcli/dev.jsonc, or the legacy .timewarp/dev.jsonc (DevCliConfigLocator,
// kanban tasks 630-002 and 632).
#endregion

namespace DevCli;

internal interface IRepoConfigService
{
  ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default);
}