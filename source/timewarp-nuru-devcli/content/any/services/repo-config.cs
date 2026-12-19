#region Purpose
// Top-level configuration model for dev.jsonc (.tools/timewarp/dev-cli/dev.jsonc, the pilot
// .tools/devcli/dev.jsonc, or the legacy .timewarp/dev.jsonc; DevCliConfigLocator picks the file).
// Provides per-repo settings for dev-cli commands.
#endregion

namespace DevCli;

internal sealed class RepoConfig
{
  public CheckVersionConfig? CheckVersionConfig { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("Attestation")]
  public AttestationConfig? AttestationConfig { get; set; }

  [System.Text.Json.Serialization.JsonPropertyName("PullRequestBuild")]
  public PullRequestBuildConfig? PullRequestBuildConfig { get; init; }
}
