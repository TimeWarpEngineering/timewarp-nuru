#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of real gh CLI and REST payload shapes through the AOT source-generated JSON context.
#endregion

#region Design
// - Both payloads are verbatim from live `gh run list --json databaseId,event,headSha,createdAt` and
//   `gh api repos/{owner}/{repo}/actions/runs/{id}/artifacts` output. The REST payload carries many fields RunArtifact
//   does not declare; System.Text.Json ignores unmapped members, so this proves the source-generated DevCliJsonContext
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

  private const string RunListJson =
    """
    [{"createdAt":"2026-06-15T14:34:37Z","databaseId":27553776617,"event":"release","headSha":"b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1"},{"createdAt":"2026-06-15T14:23:42Z","databaseId":27553073284,"event":"push","headSha":"b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1"}]
    """;

  private const string RunArtifactsJson =
    """
    {"total_count":1,"artifacts":[{"id":7641180843,"node_id":"MDg6QXJ0aWZhY3Q3NjQxMTgwODQz","name":"Packages-42","size_in_bytes":21883755,"url":"https://api.github.com/repos/TimeWarpEngineering/timewarp-nuru/actions/artifacts/7641180843","archive_download_url":"https://api.github.com/repos/TimeWarpEngineering/timewarp-nuru/actions/artifacts/7641180843/zip","expired":false,"digest":"sha256:99b15332fc86ac6dea27dfa9b1032d9e873285f655c3df3514d1a59169c69c59","created_at":"2026-06-15T14:30:42Z","updated_at":"2026-06-15T14:30:42Z","expires_at":"2026-09-13T14:23:43Z","workflow_run":{"id":27553073284,"repository_id":1024635367,"head_repository_id":1024635367,"head_branch":"master","head_sha":"b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1"}}]}
    """;

  public static async Task Run_list_array_parses_into_two_summaries()
  {
    List<CiRunSummary>? runs = JsonSerializer.Deserialize(RunListJson, DevCliJsonContext.Default.ListCiRunSummary);

    runs.ShouldNotBeNull();
    runs.Count.ShouldBe(2);

    CiRunSummary releaseCiRunSummary = runs[0];
    releaseCiRunSummary.DatabaseId.ShouldBe(27553776617);
    releaseCiRunSummary.Event.ShouldBe("release");
    releaseCiRunSummary.HeadSha.ShouldBe("b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1");
    releaseCiRunSummary.CreatedAt.ShouldBe("2026-06-15T14:34:37Z");

    CiRunSummary pushCiRunSummary = runs[1];
    pushCiRunSummary.DatabaseId.ShouldBe(27553073284);
    pushCiRunSummary.Event.ShouldBe("push");
    pushCiRunSummary.HeadSha.ShouldBe("b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1");
    pushCiRunSummary.CreatedAt.ShouldBe("2026-06-15T14:23:42Z");

    await Task.CompletedTask;
  }

  public static async Task Run_list_parse_feeds_ordering_correctly()
  {
    List<CiRunSummary>? runs = JsonSerializer.Deserialize(RunListJson, DevCliJsonContext.Default.ListCiRunSummary);
    runs.ShouldNotBeNull();

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns(runs, "b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1");

    ordered.Count.ShouldBe(2);
    ordered[0].Event.ShouldBe("push");
    ordered[0].DatabaseId.ShouldBe(27553073284);

    await Task.CompletedTask;
  }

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

  public static async Task Empty_run_list_array_parses_to_empty()
  {
    List<CiRunSummary>? runs = JsonSerializer.Deserialize("[]", DevCliJsonContext.Default.ListCiRunSummary);

    runs.ShouldNotBeNull();
    runs.ShouldBeEmpty();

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
