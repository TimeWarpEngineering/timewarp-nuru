#region Purpose
// Top-level configuration model for .tools/timewarp/dev-cli/dev.jsonc.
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
