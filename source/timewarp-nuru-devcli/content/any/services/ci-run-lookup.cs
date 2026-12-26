#region Purpose
// Share the typed workflow query and candidate projection between release preview and promotion.
#endregion

namespace DevCli;

internal static class CiRunLookup
{
  internal static Task<GhRunListResult> ListRunsAsync(string sha, CancellationToken cancellationToken) =>
    Gh.Run().List()
      .WithWorkflow("workflow.yml")
      .WithCommit(sha)
      .WithStatus("success")
      .WithNoValidation()
      .ListRunsAsync(cancellationToken);

  internal static IReadOnlyList<CiRunSummary> Candidates(IReadOnlyList<GhWorkflowRun> runs, string sha) =>
    CiRunPromotion.OrderCandidateRuns([.. runs.Select(ghWorkflowRun => new CiRunSummary
    {
      DatabaseId = ghWorkflowRun.DatabaseId,
      Event = ghWorkflowRun.Event ?? "",
      HeadSha = ghWorkflowRun.HeadSha ?? "",
      CreatedAt = ghWorkflowRun.CreatedAt.UtcDateTime.ToString("O", System.Globalization.CultureInfo.InvariantCulture)
    })], sha);
}
