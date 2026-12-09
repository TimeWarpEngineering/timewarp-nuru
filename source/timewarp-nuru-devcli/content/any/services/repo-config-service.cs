#region Purpose
// Reads per-repo dev-cli configuration from .timewarp/dev.jsonc.
// Returns an empty RepoConfig with defaults if the file does not exist.
// Uses source-generated JSON context for AOT compatibility.
// Unknown keys (e.g. a removed legacy `checkVersionStrategy`) are ignored by
// design — System.Text.Json's default deserialize behavior — so old configs
// keep parsing without a breaking error.
#endregion
#region Design
// The service owns a DevCliJsonContext instance built with the .jsonc options (case-insensitive
// names, comments skipped, trailing commas allowed); that instance's generated RepoConfig
// property is a JsonTypeInfo that carries those options. Parse deserializes through that
// JsonTypeInfo, which keeps the call on the source-generated resolver: the generic
// Deserialize<T>(string, options) overload is RequiresUnreferencedCode, which raises IL2026 and IL3050.
// options.GetTypeInfo(typeof(T)) is avoided because on net11 it trips CA2263 in consumers, and
// GetTypeInfo<T>() exists only on net11.
#endregion

namespace DevCli;

internal sealed class RepoConfigService : IRepoConfigService
{
  private const string ConfigFileName = ".timewarp/dev.jsonc";

  private static readonly DevCliJsonContext DevCliJsonContext = new(
    new System.Text.Json.JsonSerializerOptions
    {
      PropertyNameCaseInsensitive = true,
      ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip,
      AllowTrailingCommas = true
    });

  public async ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default)
  {
    string? repoRoot = Git.FindRoot();

    if (repoRoot is null)
    {
      return new RepoConfig();
    }

    string configPath = Path.Combine(repoRoot, ConfigFileName);

    if (!File.Exists(configPath))
    {
      return new RepoConfig();
    }

    string json = await File.ReadAllTextAsync(configPath, cancellationToken).ConfigureAwait(false);

    return Parse(json);
  }

  public static RepoConfig Parse(string json)
  {
    RepoConfig? repoConfig = System.Text.Json.JsonSerializer.Deserialize(json, DevCliJsonContext.RepoConfig);

    return repoConfig ?? new RepoConfig();
  }
}