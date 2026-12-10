#!/usr/bin/env -S dotnet --

#region Purpose
// Pins CiRunPromotion.OrderCandidateRuns, the candidate CI run ordering used by build-once/promote.
#endregion

#region Design
// - A push-event run wins over a later release-event run at the same commit even though its createdAt is earlier,
//   because the push run ran the full pr pipeline (build, verify-samples, test) against that exact commit while the
//   release run only re-ran it. The fixture values are live-verified `gh run list` data.
// - pull_request-event runs are never candidates: they check out GitHub's synthetic merge ref, so their artifacts come
//   from a different tree than the headSha they report and can never represent "this exact commit, tested".
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class RunSelectionOrderingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RunSelectionOrderingTests>();

  private const string HeadSha = "b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1";

  private static readonly CiRunSummary PushCiRunSummary = new()
  {
    DatabaseId = 27553073284,
    Event = "push",
    HeadSha = HeadSha,
    CreatedAt = "2026-06-15T14:23:42Z"
  };

  private static readonly CiRunSummary ReleaseCiRunSummary = new()
  {
    DatabaseId = 27553776617,
    Event = "release",
    HeadSha = HeadSha,
    CreatedAt = "2026-06-15T14:34:37Z"
  };

  public static async Task Push_preferred_over_release_at_same_sha_despite_earlier_createdAt()
  {
    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([ReleaseCiRunSummary, PushCiRunSummary], HeadSha);

    ordered.Count.ShouldBe(2);
    ordered[0].DatabaseId.ShouldBe(PushCiRunSummary.DatabaseId);
    ordered[1].DatabaseId.ShouldBe(ReleaseCiRunSummary.DatabaseId);

    await Task.CompletedTask;
  }

  public static async Task Push_preferred_regardless_of_input_order()
  {
    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([PushCiRunSummary, ReleaseCiRunSummary], HeadSha);

    ordered[0].DatabaseId.ShouldBe(PushCiRunSummary.DatabaseId);
    ordered[1].DatabaseId.ShouldBe(ReleaseCiRunSummary.DatabaseId);

    await Task.CompletedTask;
  }

  public static async Task Newest_first_within_same_event()
  {
    CiRunSummary olderCiRunSummary = new() { DatabaseId = 100, Event = "push", HeadSha = HeadSha, CreatedAt = "2026-06-15T10:00:00Z" };
    CiRunSummary newerCiRunSummary = new() { DatabaseId = 200, Event = "push", HeadSha = HeadSha, CreatedAt = "2026-06-15T11:00:00Z" };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([olderCiRunSummary, newerCiRunSummary], HeadSha);

    ordered[0].DatabaseId.ShouldBe(newerCiRunSummary.DatabaseId);
    ordered[1].DatabaseId.ShouldBe(olderCiRunSummary.DatabaseId);

    await Task.CompletedTask;
  }

  public static async Task Higher_database_id_wins_tie_on_createdAt()
  {
    CiRunSummary lowerCiRunSummary = new() { DatabaseId = 100, Event = "push", HeadSha = HeadSha, CreatedAt = "2026-06-15T10:00:00Z" };
    CiRunSummary higherCiRunSummary = new() { DatabaseId = 200, Event = "push", HeadSha = HeadSha, CreatedAt = "2026-06-15T10:00:00Z" };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([lowerCiRunSummary, higherCiRunSummary], HeadSha);

    ordered[0].DatabaseId.ShouldBe(higherCiRunSummary.DatabaseId);
    ordered[1].DatabaseId.ShouldBe(lowerCiRunSummary.DatabaseId);

    await Task.CompletedTask;
  }

  public static async Task Runs_at_a_foreign_sha_are_filtered_out()
  {
    CiRunSummary foreignCiRunSummary = new() { DatabaseId = 999, Event = "push", HeadSha = "0000000000000000000000000000000000000f", CreatedAt = PushCiRunSummary.CreatedAt };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([PushCiRunSummary, foreignCiRunSummary], HeadSha);

    ordered.Count.ShouldBe(1);
    ordered[0].DatabaseId.ShouldBe(PushCiRunSummary.DatabaseId);

    await Task.CompletedTask;
  }

  public static async Task Empty_run_list_yields_empty_result()
  {
    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([], HeadSha);
    ordered.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task No_runs_at_the_target_sha_yields_empty_result()
  {
    CiRunSummary foreignCiRunSummary = new() { DatabaseId = PushCiRunSummary.DatabaseId, Event = PushCiRunSummary.Event, HeadSha = "0000000000000000000000000000000000000f", CreatedAt = PushCiRunSummary.CreatedAt };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([foreignCiRunSummary], HeadSha);
    ordered.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task Sha_comparison_is_case_sensitive_ordinal()
  {
    CiRunSummary upperCaseShaCiRunSummary = new() { DatabaseId = PushCiRunSummary.DatabaseId, Event = PushCiRunSummary.Event, HeadSha = HeadSha.ToUpperInvariant(), CreatedAt = PushCiRunSummary.CreatedAt };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([upperCaseShaCiRunSummary], HeadSha);
    ordered.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task Pull_request_event_run_is_excluded_even_when_it_is_the_only_candidate()
  {
    CiRunSummary pullRequestCiRunSummary = new() { DatabaseId = 555, Event = "pull_request", HeadSha = HeadSha, CreatedAt = "2026-06-15T14:00:00Z" };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([pullRequestCiRunSummary], HeadSha);

    ordered.ShouldBeEmpty();

    await Task.CompletedTask;
  }

  public static async Task Mixed_pull_request_and_push_at_same_sha_only_considers_push()
  {
    CiRunSummary pullRequestCiRunSummary = new() { DatabaseId = 555, Event = "pull_request", HeadSha = HeadSha, CreatedAt = "2026-06-15T14:00:00Z" };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([pullRequestCiRunSummary, PushCiRunSummary], HeadSha);

    ordered.Count.ShouldBe(1);
    ordered[0].DatabaseId.ShouldBe(PushCiRunSummary.DatabaseId);
    ordered[0].Event.ShouldBe("push");

    await Task.CompletedTask;
  }

  public static async Task Pull_request_release_and_push_all_at_same_sha_orders_push_first_and_excludes_pull_request()
  {
    CiRunSummary pullRequestCiRunSummary = new() { DatabaseId = 555, Event = "pull_request", HeadSha = HeadSha, CreatedAt = "2026-06-15T14:40:00Z" };

    IReadOnlyList<CiRunSummary> ordered = CiRunPromotion.OrderCandidateRuns([pullRequestCiRunSummary, ReleaseCiRunSummary, PushCiRunSummary], HeadSha);

    ordered.Count.ShouldBe(2);
    ordered[0].DatabaseId.ShouldBe(PushCiRunSummary.DatabaseId);
    ordered[1].DatabaseId.ShouldBe(ReleaseCiRunSummary.DatabaseId);

    await Task.CompletedTask;
  }
}

}
