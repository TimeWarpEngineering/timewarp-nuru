#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the green-key-v1 rules (task 540, enable task 603): manifest, event class,
// marker choice, carry order, the acted skip line, and the workflow that skips.
#endregion

#region Design
// - The whole file is #if !JARIBU_MULTI: the rules compile only into this directory's standalone props. Listed in
//   CiTestExcludes and run by run-standalone-tests.cs. Manual:
//   dotnet run --file tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs
// - A workflow job `if` is evaluated before the matrix exists, so reading matrix there is a workflow-file error; step
//   `if`s below runs-on may read matrix.stage.
// - Task 630-003: no blanket .tools/** exclusion. A config, baseline, or hook under .tools/ or the legacy
//   .timewarp/ and .githooks/ paths is a code input, so moving or editing one needs a fresh key. Task 632 adds
//   the vendor paths under .tools/timewarp/.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class GreenKeyRulesTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<GreenKeyRulesTests>();

  private const string PinnedManifest =
    "green-key-v1\n"
    + "sdk 11.0.0\n"
    + "global.json abcdef\n"
    + "workflow .github/workflows/workflow.yml 111111\n"
    + "script .github/scripts/build.sh 222222\n"
    + "runner dpkg:abc\n"
    + "images none\n"
    + "tree readme.md 333333\n"
    + "tree source/app.cs 444444\n";

  private const string PinnedKey = "46f6f62f0418508c38629450c2b8c2ec5b61061d8ead8763408304d9783f0761";

  public static async Task Manifest_hash_matches_the_pinned_text()
  {
    GreenKeyManifest.Hash(PinnedManifest).ShouldBe(PinnedKey);
    await Task.CompletedTask;
  }

  public static async Task From_ls_tree_drops_non_code_paths()
  {
    string lsTree =
      "100644 blob abcdef\tglobal.json\n"
      + "100644 blob 111111\t.github/workflows/workflow.yml\n"
      + "100644 blob 222222\t.github/scripts/build.sh\n"
      + "100644 blob 333333\treadme.md\n"
      + "100644 blob 444444\tsource/app.cs\n"
      + "100644 blob 555555\tkanban/task.md\n"
      + "100644 blob 666666\tchangelog.md\n"
      + "100644 blob 777777\tassets/mascot/nuru.png\n"
      + "100644 blob 888888\tassets/timewarp-nuru-avatar.svg\n";

    GreenKeyComputation computedGreenKeyComputation = GreenKeyTree.FromLsTree(lsTree, "11.0.0", "dpkg:abc", [], NuruGreenKey.GreenKeyPaths);
    computedGreenKeyComputation.Key.ShouldBe(PinnedKey);
    computedGreenKeyComputation.Manifest.ShouldBe(PinnedManifest);
    computedGreenKeyComputation.TreeCount.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task Excluded_prefixes_must_end_in_a_slash()
  {
    foreach (string prefix in new[] { "", "kanban" })
    {
      ArgumentException argumentException = Should.Throw<ArgumentException>(
        () => new GreenKeyPaths(["notes/", prefix], []));
      argumentException.Message.ShouldContain($"'{prefix}'");
      argumentException.Message.ShouldContain("must end in '/'");
    }

    await Task.CompletedTask;
  }

  public static async Task Consumer_exclusions_replace_nuru_paths_and_keep_explicit_components()
  {
    GreenKeyPaths greenKeyPaths = new(["notes/", ".github/"], ["skip.md"]);
    const string Tree = "100644 blob 111111\tkanban/task.md\n"
      + "100644 blob 222222\tnotes/a.md\n"
      + "100644 blob 333333\tskip.md\n"
      + "100644 blob 444444\t.github/scripts/build.sh\n"
      + "100644 blob 555555\tnotes-extra/a.md\n";
    GreenKeyComputation greenKeyComputation = GreenKeyTree.FromLsTree(Tree, "11", "runner", [], greenKeyPaths);
    greenKeyComputation.TreeCount.ShouldBe(2);
    greenKeyComputation.Manifest.ShouldContain("tree kanban/task.md 111111");
    greenKeyComputation.Manifest.ShouldContain("tree notes-extra/a.md 555555");
    greenKeyComputation.Manifest.ShouldContain("script .github/scripts/build.sh 444444");
    await Task.CompletedTask;
  }

  public static async Task Code_inputs_keep_packed_files_and_drop_nuru_exclusions()
  {
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("readme.md").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("assets/logo.png").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("source/app.cs").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("kanban/task.md").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("documentation/guide.md").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".agent/notes.md").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".claude/settings.json").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("skills/tw-nuru/SKILL.md").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("assets/mascot/nuru.png").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("changelog.md").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("assets/timewarp-nuru-avatar.svg").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath("global.json").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".github/workflows/workflow.yml").ShouldBeFalse();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".github/scripts/build.sh").ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Tool_config_baselines_and_hooks_stay_code_inputs_in_both_layouts()
  {
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/devcli/dev.jsonc").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/ganda/audit/suppression-baseline.json").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/ganda/audit/line-cap-baseline.json").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/ganda/hooks/pre-commit").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".timewarp/dev.jsonc").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".timewarp/suppression-baseline.json").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".githooks/pre-commit").ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Vendor_scoped_tool_paths_stay_code_inputs()
  {
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/timewarp/dev-cli/dev.jsonc").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/timewarp/ganda/audit/suppression-baseline.json").ShouldBeTrue();
    NuruGreenKey.GreenKeyPaths.IsCodeInputPath(".tools/timewarp/ganda/audit/line-cap-baseline.json").ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Event_class_matches_the_ledger_rules()
  {
    Classify("push", "refs/heads/master", "o/r", "o/r", false).ShouldBe((GreenKeyDisposition.Candidate, "master-push"));
    Classify("push", "refs/heads/feature", "o/r", null, false).ShouldBe((GreenKeyDisposition.Excluded, "non-master-push"));
    Classify("pull_request", "refs/pull/1/merge", "o/r", "o/r", false)
      .ShouldBe((GreenKeyDisposition.Candidate, "same-repo-pull-request"));
    Classify("pull_request", "refs/pull/1/merge", "o/r", "fork/r", false)
      .ShouldBe((GreenKeyDisposition.Fork, "fork-pull-request"));
    Classify("pull_request", "refs/pull/1/merge", "o/r", null, false)
      .ShouldBe((GreenKeyDisposition.Fork, "pull-request-repo-unknown"));
    Classify("release", "refs/tags/v1", "o/r", null, false).ShouldBe((GreenKeyDisposition.Excluded, "release"));
    Classify("schedule", "refs/heads/master", "o/r", null, false).ShouldBe((GreenKeyDisposition.Excluded, "schedule"));
    Classify("workflow_dispatch", "refs/heads/master", "o/r", null, false)
      .ShouldBe((GreenKeyDisposition.Excluded, "workflow_dispatch"));
    Classify(null, null, null, null, false).ShouldBe((GreenKeyDisposition.Excluded, "not-a-candidate-event"));
    Classify("push", "refs/heads/master", "o/r", null, true).ShouldBe((GreenKeyDisposition.Excluded, "release"));
    await Task.CompletedTask;
  }

  public static async Task Marker_selects_the_earliest_live_artifact()
  {
    const string Key = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    GreenKeyArtifactRow newerGreenKeyArtifactRow = new(20, false, "2026-02-01T00:00:00Z", 9, "bbb");
    GreenKeyArtifactRow olderGreenKeyArtifactRow = new(11, false, "2026-01-01T00:00:00Z", 3, "aaa");
    GreenKeyArtifactRow expiredGreenKeyArtifactRow = new(1, true, "2025-01-01T00:00:00Z", 2, "old");
    GreenKeyArtifactRow tiedLaterGreenKeyArtifactRow = new(12, false, "2026-01-01T00:00:00Z", 4, "ccc");

    GreenKeyMarker? greenKeyMarker = GreenKeyMarkers.SelectMarker(Key, [newerGreenKeyArtifactRow, tiedLaterGreenKeyArtifactRow, expiredGreenKeyArtifactRow, olderGreenKeyArtifactRow]);
    greenKeyMarker.ShouldNotBeNull();
    greenKeyMarker!.ArtifactId.ShouldBe(11);
    greenKeyMarker.RunId.ShouldBe(3);
    GreenKeyMarkers.SelectMarker(Key, [expiredGreenKeyArtifactRow]).ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task Carry_candidates_are_newest_master_rows()
  {
    GreenKeyMarkers.TryParseArtifactRow(
      """{"id":7,"expired":false,"created_at":"2026-06-01T00:00:00Z","workflow_run":{"id":70,"repository_id":1,"head_repository_id":1,"head_sha":"abc","head_branch":"master"}}""",
      out GreenKeyArtifactRow parsedGreenKeyArtifactRow).ShouldBeTrue();
    parsedGreenKeyArtifactRow.HeadBranch.ShouldBe(GreenKeySkip.MasterBranchName);
    parsedGreenKeyArtifactRow.RunId.ShouldBe(70L);
    GreenKeyMarkers.ArtifactListJq.ShouldContain("workflow_run");

    GreenKeyArtifactRow[] rows =
    [
      new(1, false, "2026-01-01T00:00:00Z", 10, "a", "master"),
      new(2, false, "2026-03-01T00:00:00Z", 30, "c", "master"),
      new(3, false, "2026-03-01T00:00:00Z", 30, "c-dup", "master"),
      new(4, true, "2026-04-01T00:00:00Z", 40, "expired", "master"),
      new(5, false, "2026-02-01T00:00:00Z", 20, "b", "master"),
      new(6, false, "2026-05-01T00:00:00Z", 50, "pr", "task/540-enable"),
      new(8, false, "2026-05-02T00:00:00Z", 60, "missing", null)
    ];

    GreenKeySkip.CarryCandidateRuns(rows).ShouldBe([30L, 20L, 10L]);
    await Task.CompletedTask;
  }

  public static async Task Master_push_after_green_pull_request_packs_without_testing()
  {
    GreenKeyMarkers.TryParseArtifactRow(
      """{"id":7,"expired":false,"workflow_run":{"id":70,"repository_id":1,"head_repository_id":1,"head_branch":"task/665"}}""",
      out GreenKeyArtifactRow greenKeyArtifactRow).ShouldBeTrue();
    GreenKeyMarker? greenKeyMarker = GreenKeyMarkers.SelectMarker(PinnedKey, [greenKeyArtifactRow]);
    greenKeyMarker.ShouldNotBeNull();
    (PackageProbe packageProbe, long? carryRun) = await GreenKeySkip.FindCarryAsync([greenKeyArtifactRow], _ => throw new InvalidOperationException("Unexpected probe"));
    carryRun.ShouldBeNull();
    GreenKeyRunKind greenKeyRunKind = GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, greenKeyMarker is not null, false, true, packageProbe);
    GreenKeyLog.RunKindName(greenKeyRunKind).ShouldBe("pack-only");
  }

  public static async Task Failed_probe_requires_full_run()
  {
    GreenKeyArtifactRow greenKeyArtifactRow = new(1, false, null, 10, "abc", "master");
    (PackageProbe packageProbe, long? carryRun) = await GreenKeySkip.FindCarryAsync([greenKeyArtifactRow], _ => Task.FromResult(PackageProbe.Unknown));
    carryRun.ShouldBeNull();
    GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, true, false, true, packageProbe).ShouldBe(GreenKeyRunKind.Full);
  }

  public static async Task Fork_and_missing_repository_ids_cannot_supply_markers()
  {
    GreenKeyMarkers.TryParseArtifactRow(
      """{"id":7,"workflow_run":{"id":70,"repository_id":1,"head_repository_id":2,"head_branch":"master"}}""",
      out _).ShouldBeFalse();
    GreenKeyMarkers.TryParseArtifactRow("""{"id":7,"workflow_run":{"id":70}}""", out _).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Only_live_same_repository_push_packages_can_be_carried()
  {
    const string Live = """
      {"artifacts":[{"name":"Packages-12","expired":false,"workflow_run":{"id":70,"repository_id":1,"head_repository_id":1}}]}
      """;
    GreenKeySkip.CheckRunEvent("push\n").ShouldBeNull();
    GreenKeySkip.CheckRunEvent("pull_request").ShouldBe(PackageProbe.None);
    GreenKeySkip.CheckRunEvent("").ShouldBe(PackageProbe.Unknown);
    GreenKeySkip.CheckPackages(Live, 70).ShouldBe(PackageProbe.Live);
    GreenKeySkip.CheckPackages(Live, 71).ShouldBe(PackageProbe.None);
    GreenKeySkip.CheckPackages(Live.Replace("false", "true", StringComparison.Ordinal), 70).ShouldBe(PackageProbe.None);
    GreenKeySkip.CheckPackages(Live.Replace("Packages-", "other-", StringComparison.Ordinal), 70).ShouldBe(PackageProbe.None);
    GreenKeySkip.CheckPackages(
      """{"artifacts":[{"name":"Packages-12","expired":false,"workflow_run":{"id":70,"repository_id":1,"head_repository_id":2}}]}""",
      70).ShouldBe(PackageProbe.None);
    GreenKeySkip.CheckPackages("""{"artifacts":[{"name":"Packages-12","expired":false}]}""", 70).ShouldBe(PackageProbe.None);
    GreenKeySkip.CheckPackages("not-json", 70).ShouldBe(PackageProbe.Unknown);
    await Task.CompletedTask;
  }

  public static async Task Force_trailer_is_case_insensitive()
  {
    GreenKeySkip.IsForceFullRun("full-run").ShouldBeTrue();
    GreenKeySkip.IsForceFullRun("Full-Run\n").ShouldBeTrue();
    GreenKeySkip.IsForceFullRun("other").ShouldBeFalse();
    GreenKeySkip.IsForceFullRun(null).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Run_kind_matches_phase_two()
  {
    GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, true, false, false, PackageProbe.None).ShouldBe(GreenKeyRunKind.Skip);
    GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, true, false, true, PackageProbe.Live).ShouldBe(GreenKeyRunKind.Skip);
    GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, true, false, true, PackageProbe.None).ShouldBe(GreenKeyRunKind.PackOnly);
    GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, true, true, true, PackageProbe.Live).ShouldBe(GreenKeyRunKind.Full);
    GreenKeySkip.RunKind(GreenKeyDisposition.Candidate, false, false, false, PackageProbe.None).ShouldBe(GreenKeyRunKind.Full);
    GreenKeySkip.RunKind(GreenKeyDisposition.Fork, true, false, false, PackageProbe.None).ShouldBe(GreenKeyRunKind.Full);
    GreenKeySkip.RunKind(GreenKeyDisposition.Excluded, true, false, true, PackageProbe.Live).ShouldBe(GreenKeyRunKind.Full);
    await Task.CompletedTask;
  }

  public static async Task Lookup_results_round_trip_through_workflow_text_and_unknown_values_mean_error()
  {
    (LookupResult Result, string Text)[] cases =
    [
      (LookupResult.Hit, "hit"),
      (LookupResult.Miss, "miss"),
      (LookupResult.Excluded, "excluded"),
      (LookupResult.Error, "error")
    ];
    foreach ((LookupResult lookupResult, string text) in cases)
    {
      GreenKeyLog.LookupResultName(lookupResult).ShouldBe(text);
      GreenKeyLog.ParseLookupResult(text).ShouldBe(lookupResult);
      string line = GreenKeyLog.FormatPipelineEnd(lookupResult, GreenKeyLog.Failed, "abc", "1", "def");
      line.ShouldContain(" earlier=" + text + " false_skip=" + (lookupResult == LookupResult.Hit ? "true" : "false"));
    }

    GreenKeyLog.ParseLookupResult(null).ShouldBe(LookupResult.Error);
    GreenKeyLog.ParseLookupResult("").ShouldBe(LookupResult.Error);
    GreenKeyLog.ParseLookupResult("unknown").ShouldBe(LookupResult.Error);
    await Task.CompletedTask;
  }

  public static async Task End_line_marks_a_failed_hit_and_leaves_path_skips_out_of_the_rate()
  {
    string failed = GreenKeyLog.FormatPipelineEnd(LookupResult.Hit, GreenKeyLog.Failed, "abc", "1", "def");
    failed.ShouldContain("false_skip=true");
    failed.ShouldContain("rate=in");

    string skipped = GreenKeyLog.FormatPipelineEnd(LookupResult.Miss, GreenKeyLog.PathSkipped, "abc", "1", "def");
    skipped.ShouldContain("false_skip=false");
    skipped.ShouldContain("rate=out");
    skipped.ShouldContain("pipeline=path-skipped");

    string passed = GreenKeyLog.FormatPipelineEnd(LookupResult.Hit, GreenKeyLog.Succeeded, "abc", "1", "def");
    passed.ShouldContain("false_skip=false");
    passed.ShouldContain("rate=in");

    string cancelled = GreenKeyLog.FormatPipelineEnd(LookupResult.Hit, GreenKeyLog.Cancelled, "abc", "1", "def");
    cancelled.ShouldContain("pipeline=cancelled");
    cancelled.ShouldContain("false_skip=false");
    cancelled.ShouldContain("rate=out");

    string keySkipped = GreenKeyLog.FormatPipelineEnd(LookupResult.Hit, GreenKeyLog.KeySkipped, "abc", "1", "def");
    keySkipped.ShouldContain("pipeline=key-skipped");
    keySkipped.ShouldContain("false_skip=false");
    keySkipped.ShouldContain("rate=out");
    GreenKeyLog.CountsTowardHitRate(GreenKeyLog.KeySkipped).ShouldBeFalse();
    GreenKeyLog.CountsTowardHitRate(GreenKeyLog.RunPackOnly).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Acted_line_names_the_trusted_run_and_the_carry()
  {
    GreenKeyMarker trustedGreenKeyMarker = new(PinnedKey, 42, "deadbeef", 7);
    string skip = GreenKeyLog.FormatSkip(PinnedKey, "9", "abc", trustedGreenKeyMarker, 44);
    skip.ShouldBe(
      "green-key-v1 skip=yes key=" + PinnedKey
      + " run=9 commit=abc trusted_run=42 trusted_commit=deadbeef carry_run=44");
    skip.ShouldNotContain("shadow=log-only");

    string pack = GreenKeyLog.FormatPackOnly(PinnedKey, "9", "abc", trustedGreenKeyMarker, "no-packages-to-carry");
    pack.ShouldContain("skip=pack-only");
    pack.ShouldContain("carry=no-packages-to-carry");

    string declined = GreenKeyLog.FormatSkipDeclined(PinnedKey, "9", "abc", "carry-unknown");
    declined.ShouldContain("skip=no");
    declined.ShouldContain("reason=carry-unknown");

    string? acted = GreenKeyLog.FormatActed(
      GreenKeyRunKind.Skip,
      "carried",
      PinnedKey,
      "9",
      "abc",
      trustedGreenKeyMarker,
      44,
      LookupResult.Hit);
    acted.ShouldNotBeNull();
    acted!.ShouldContain("skip=yes");
    acted.ShouldContain("carry_run=44");
    GreenKeyLog.FormatActed(GreenKeyRunKind.Full, "miss", PinnedKey, "9", "abc", null, null, LookupResult.Miss).ShouldBeNull();

    string would = GreenKeyLog.FormatWould(GreenKeyRunKind.Full, "miss", PinnedKey, "9", "abc", null);
    would.ShouldContain("mode=skip");
    would.ShouldContain("would=full");
    would.ShouldNotContain("shadow=log-only");
    would.ShouldNotContain("skip=yes");
    await Task.CompletedTask;
  }

  public static async Task Enable_acts_on_the_run_kind()
  {
    GreenKeyLog.RunKindName(GreenKeyRunKind.Skip).ShouldBe(GreenKeyLog.RunSkip);
    GreenKeyLog.PipelineFor("skip", "skipped", "success").ShouldBe(GreenKeyLog.KeySkipped);
    GreenKeyLog.PipelineFor("skip", "skipped", "failure").ShouldBe(GreenKeyLog.KeySkipFailed);
    GreenKeyLog.PipelineFor("skip", "cancelled", "success").ShouldBe(GreenKeyLog.Cancelled);
    GreenKeyLog.PipelineFor("pack-only", "success", "skipped").ShouldBe(GreenKeyLog.RunPackOnly);
    GreenKeyLog.PipelineFor("pack-only", "failure", "skipped").ShouldBe(GreenKeyLog.PackOnlyFailed);
    GreenKeyLog.PipelineFor("full", "success", "skipped").ShouldBe(GreenKeyLog.Succeeded);
    GreenKeyLog.PipelineFor("full", "failure", "skipped").ShouldBe(GreenKeyLog.Failed);
    GreenKeyLog.PipelineFor(null, "success", null).ShouldBe(GreenKeyLog.Succeeded);
    await Task.CompletedTask;
  }

  public static async Task Runner_describe_and_workflow_image_pulls()
  {
    GreenKeyRunnerImage.Describe("ubuntu24", "20260101.1.1", "ABCDEF")
      .ShouldBe("hosted-image:ubuntu24:20260101.1.1|dpkg:abcdef");
    GreenKeyRunnerImage.Describe(null, null, "abc").ShouldBe("dpkg:abc");
    GreenKeyRunnerImage.Describe(null, null, null).ShouldBe("unknown");

    string workflow = File.ReadAllText(Path.Combine(RepoRoot(), ".github", "workflows", "workflow.yml"));
    GreenKeyRunnerImage.FindImagePulls(workflow).ShouldBeEmpty();
    GreenKeyRunnerImage.FindImagePulls("docker pull example.invalid/app:1\nimage: other.invalid/job:2\n")
      .ShouldBe(["example.invalid/app:1", "other.invalid/job:2"]);
    GreenKeyManifest.IsKey(PinnedKey).ShouldBeTrue();
    GreenKeyManifest.IsKey("abc").ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Push_paths_ignore_matches_manifest_exclusions()
  {
    string[] workflow = await File.ReadAllLinesAsync(Path.Combine(RepoRoot(), GreenKeyManifest.WorkflowPath)).ConfigureAwait(false);
    string[] ignored =
    [
      .. workflow
        .Where(line => !string.IsNullOrWhiteSpace(line) && !line.TrimStart().StartsWith('#'))
        .SkipWhile(line => line != "  push:")
        .Skip(1)
        .TakeWhile(line => line.StartsWith("    ", StringComparison.Ordinal))
        .SkipWhile(line => line != "    paths-ignore:")
        .Skip(1)
        .TakeWhile(line => line.StartsWith("      - ", StringComparison.Ordinal))
        .Select(line => line.TrimStart()[2..].Trim().Trim('\'', '"'))
        .Order(StringComparer.Ordinal)
    ];

    ignored.Length.ShouldBeGreaterThan(0);
    ignored.ShouldBe(NuruGreenKey.GreenKeyPaths.ExcludedPatterns.Order(StringComparer.Ordinal).ToArray());
  }

  public static async Task Workflow_skips_stages_and_republishes_carried_packages()
  {
    string workflow = File.ReadAllText(Path.Combine(RepoRoot(), ".github", "workflows", "workflow.yml"));
    workflow.ShouldContain("workflow --stage green-key\n");
    workflow.ShouldContain("workflow --stage green-key-skip\n");
    workflow.ShouldContain("workflow --stage green-key-finish\n");
    workflow.ShouldContain("retention-days: 90");
    workflow.ShouldContain("needs: [changes, stage, green-key]");
    workflow.ShouldContain("needs: [changes, green-key]");
    workflow.ShouldContain("!= 'skip'");
    workflow.ShouldNotContain("!= 'pack-only' || matrix.stage == 'build'");
    workflow.ShouldContain("== 'pack-only' && '[\"build\"]'");
    workflow.ShouldContain("'[\"build\",\"samples\",\"test-multi\",\"test-standalone\"]'");
    workflow.ShouldContain("GREEN_KEY_STARTED_TICKS=");
    workflow.ShouldContain("green-key-seconds=");
    workflow.ShouldContain("GREEN_KEY_CARRY_RUN:");
    workflow.ShouldContain("GREEN_KEY_RUN:");
    workflow.ShouldContain("GREEN_KEY_STAGE:");
    workflow.ShouldContain("GREEN_KEY_CARRY:");
    workflow.ShouldContain("name: Packages-${{ github.run_number }}");
    workflow.ShouldContain("steps.green-key-carry.outcome == 'success'");
    workflow.ShouldContain("!cancelled() &&");
    workflow.ShouldContain("steps.green-key-checkout.outcome == 'success'");
    workflow.ShouldContain("steps.green-key-setup.outcome == 'success'");
    workflow.ShouldContain("ci-finish-seconds=");
    workflow.ShouldContain("pipeline=key-skipped");

    int greenKeyAt = workflow.IndexOf("\n  green-key:\n", StringComparison.Ordinal);
    int stageAt = workflow.IndexOf("\n  stage:\n", StringComparison.Ordinal);
    int ciAt = workflow.IndexOf("\n  ci:\n", stageAt, StringComparison.Ordinal);
    greenKeyAt.ShouldBeGreaterThan(0);
    string greenKeyJob = workflow[greenKeyAt..stageAt];
    greenKeyJob.ShouldContain("continue-on-error: true");
    greenKeyJob.ShouldNotContain("head.repo");
    greenKeyJob.ShouldContain("github.event_name == 'push' &&");
    stageAt.ShouldBeGreaterThan(0);
    ciAt.ShouldBeGreaterThan(stageAt);
    string stageJob = workflow[stageAt..ciAt];
    stageJob.ShouldContain("needs.changes.outputs.code");
    stageJob.ShouldContain("green_key_run");
    stageJob.ShouldContain("fromJSON(");
    int stageIfAt = stageJob.IndexOf("if: >-", StringComparison.Ordinal);
    int stageRunsOnAt = stageJob.IndexOf("runs-on:", StringComparison.Ordinal);
    stageIfAt.ShouldBeGreaterThan(0);
    stageRunsOnAt.ShouldBeGreaterThan(stageIfAt);
    stageJob[stageIfAt..stageRunsOnAt].ShouldNotContain("matrix");
    await Task.CompletedTask;
  }

  private static (GreenKeyDisposition Disposition, string Reason) Classify(
    string? eventName,
    string? githubRef,
    string? repository,
    string? headRepository,
    bool releaseMode)
  {
    GreenKeyDisposition greenKeyDisposition = GreenKeyEvent.Classify(
      eventName,
      githubRef,
      repository,
      headRepository,
      releaseMode,
      out string reason);
    return (greenKeyDisposition, reason);
  }

  private static string RepoRoot()
  {
    string start = AppContext.GetData("EntryPointFileDirectoryPath") as string ?? Directory.GetCurrentDirectory();
    DirectoryInfo? directoryInfo = new(start);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-nuru.slnx")))
      {
        return directoryInfo.FullName;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("timewarp-nuru.slnx was not found.");
  }
}

}
#endif
