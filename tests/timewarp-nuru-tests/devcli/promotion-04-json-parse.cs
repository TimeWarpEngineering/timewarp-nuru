#!/usr/bin/env -S dotnet --

#region Purpose
// Pin parsing of a real GitHub REST artifact response through the AOT JSON context.
#endregion

#region Design
// The response includes fields RunArtifact does not declare.
// System.Text.Json ignores unmapped members, so this proves the source-generated DevCliJsonContext
//   tolerates the full real response shape and not just a trimmed fixture.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Text.Json;
using global::DevCli;

[TestTag("DevCli")]
public class PromotionJsonParseTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PromotionJsonParseTests>();

  private const string RunArtifactsJson =
    """
    {"total_count":1,"artifacts":[{"id":7641180843,"node_id":"MDg6QXJ0aWZhY3Q3NjQxMTgwODQz","name":"Packages-42","size_in_bytes":21883755,"url":"https://api.github.com/repos/TimeWarpEngineering/timewarp-nuru/actions/artifacts/7641180843","archive_download_url":"https://api.github.com/repos/TimeWarpEngineering/timewarp-nuru/actions/artifacts/7641180843/zip","expired":false,"digest":"sha256:99b15332fc86ac6dea27dfa9b1032d9e873285f655c3df3514d1a59169c69c59","created_at":"2026-06-15T14:30:42Z","updated_at":"2026-06-15T14:30:42Z","expires_at":"2026-09-13T14:23:43Z","workflow_run":{"id":27553073284,"repository_id":1024635367,"head_repository_id":1024635367,"head_branch":"master","head_sha":"b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1"}}]}
    """;

  public static async Task Run_artifacts_response_parses_ignoring_unmapped_fields()
  {
    RunArtifactListResponse? runArtifactListResponse = JsonSerializer.Deserialize(RunArtifactsJson, DevCliJsonContext.Default.RunArtifactListResponse);

    runArtifactListResponse.ShouldNotBeNull();
    runArtifactListResponse.Artifacts.Count.ShouldBe(1);

    RunArtifact runArtifact = runArtifactListResponse.Artifacts[0];
    runArtifact.Id.ShouldBe(7641180843);
    runArtifact.Name.ShouldBe("Packages-42");
    runArtifact.Expired.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Run_artifacts_parse_feeds_selection_correctly()
  {
    RunArtifactListResponse? runArtifactListResponse = JsonSerializer.Deserialize(RunArtifactsJson, DevCliJsonContext.Default.RunArtifactListResponse);
    runArtifactListResponse.ShouldNotBeNull();

    PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact(runArtifactListResponse.Artifacts);

    packagesArtifactOutcome.PackagesArtifactStatus.ShouldBe(PackagesArtifactStatus.Found);
    packagesArtifactOutcome.RunArtifact.ShouldNotBeNull();
    packagesArtifactOutcome.RunArtifact.Name.ShouldBe("Packages-42");

    await Task.CompletedTask;
  }

  public static async Task Empty_artifacts_array_parses_to_empty()
  {
    RunArtifactListResponse? runArtifactListResponse = JsonSerializer.Deserialize("""{"total_count":0,"artifacts":[]}""", DevCliJsonContext.Default.RunArtifactListResponse);

    runArtifactListResponse.ShouldNotBeNull();
    runArtifactListResponse.Artifacts.ShouldBeEmpty();

    await Task.CompletedTask;
  }
}

}
