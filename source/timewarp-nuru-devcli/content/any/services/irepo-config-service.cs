#region Purpose
// Abstraction for reading per-repo configuration from .tools/timewarp/dev-cli/dev.jsonc.
#endregion

namespace DevCli;

internal interface IRepoConfigService
{
  ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default);
}