#region Purpose
// AOT-compatible JSON serialization context for dev-cli config types.
// Required because the dev CLI is published with PublishAot=true,
// which disables reflection-based serialization.
#endregion

namespace DevCli;

[System.Text.Json.Serialization.JsonSerializable(typeof(RepoConfig))]
[System.Text.Json.Serialization.JsonSerializable(typeof(CheckVersionConfig))]
[System.Text.Json.Serialization.JsonSerializable(typeof(AttestationConfig))]
[System.Text.Json.Serialization.JsonSerializable(typeof(PullRequestBuildConfig))]
[System.Text.Json.Serialization.JsonSerializable(typeof(NuGetVersionIndex))]
[System.Text.Json.Serialization.JsonSerializable(typeof(NuGetServiceIndex))]
[System.Text.Json.Serialization.JsonSerializable(typeof(MsBuildEvaluationOutput))]
[System.Text.Json.Serialization.JsonSerializable(typeof(List<CiRunSummary>))]
[System.Text.Json.Serialization.JsonSerializable(typeof(RunArtifactListResponse))]
[System.Text.Json.Serialization.JsonSerializable(typeof(AttestationNoteDto))]
[System.Text.Json.Serialization.JsonSerializable(typeof(DevDoctorReport))]
internal sealed partial class DevCliJsonContext : System.Text.Json.Serialization.JsonSerializerContext;