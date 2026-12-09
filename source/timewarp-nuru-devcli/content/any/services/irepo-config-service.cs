#region Purpose
// Abstraction for reading per-repo dev-cli configuration from .timewarp/dev.jsonc.
#endregion

namespace DevCli;

internal interface IRepoConfigService
{
  ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default);
}