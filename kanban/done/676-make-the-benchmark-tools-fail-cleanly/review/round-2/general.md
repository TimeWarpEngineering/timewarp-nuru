# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c4b80ba2d88f67c1502e6d560558c22e8668c6e4..c8a69a39f9f2c35e8ccfd8958f6695d09ac55599
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/services/benchmark-base-checkout.cs:120

Violation, fixed. A cancel during the checkout left a locked worktree entry registered, because a single `--force` refuses a locked worktree and prune skips it. DisposeAsync now passes `--force` twice, and the Design region says why. The new test Cancellation_during_checkout_removes_the_locked_worktree cancels while the smudge filter is running. It asserts that the lock file exists before the cancel, then OperationCanceledException, no temp container and an unchanged `git worktree list --porcelain`. The smoke entry in `### How to validate` is corrected.

### M2 — Severity: bug — Status: fixed

- Location: runfiles/aot-benchmark.cs:195

Violation, fixed. The script ignored hyperfine's exit code. It now keeps the code and treats a non-zero exit or a missing Markdown export as a failure. In that case it prints the code, writes the report without timings, sets exit code 1 and does not move the export over `hyperfine-results.md`. The finally block deletes the temporary export. The recorded smoke cases cover a partial export with exit 1, no export with exit 1, and no export with exit 0. The JSON export of the same run is tracked separately as M3.

### M3 — Severity: bug — Status: open

- Location: runfiles/aot-benchmark.cs:173

Violation. A failed hyperfine run still overwrites the tracked JSON timings. The Markdown export goes to a temporary file, but `--export-json` (line 178) points straight at the tracked `results/hyperfine-results.json`. Trigger (produced, same as M2): hyperfine exits non-zero or is killed part way, for example on a full disk or an out-of-memory kill. Hyperfine's upstream source (master, src/export/mod.rs and src/benchmark/scheduler.rs) creates, and so empties, each export file when it parses its arguments, then rewrites it after every benchmark. Impact: the previous JSON is replaced by an empty or partial file while `hyperfine-results.md` keeps the old run, so the two tracked result files disagree. `## Results` says only a successful run publishes new timings, which is not true for the JSON. The generated report does not read the JSON, so the report is not affected. This comes from reading the code; hyperfine is not installed here and I ran no repro. Fix: export the JSON to a temporary file for this run as well, move it over `hyperfine-results.json` only on the success path next to the Markdown move, and delete the temporary file in the same finally block. If nobody needs the JSON, dropping `--export-json` and the tracked file is the smaller change; no code in the repo reads it. Recurrence: extend the M2 smoke cases in `### How to validate` so the stub also writes PARTIAL to the `--export-json` path and exits 1. Expect an unchanged `hyperfine-results.json` and no temporary JSON left behind, and expect a successful run to publish the new JSON.

## Reviewer notes

Reviewed the fix delta 6ed4cc8f6..c8a69a39f in `aot-benchmark.cs`, `benchmark-base-checkout.cs` and `benchmark-03-base-checkout.cs`, read against the full task diff, the task card, the goal restatement and the updated `## Results` and `### How to validate`. M1 is fixed: the double `--force` clears a worktree locked as initializing, and the new test cancels at the right moment and would fail with a single `--force`. M2 is fixed for the exit code, the report and the tracked Markdown. One new bug on the same failure path, M3: the JSON export still goes directly to the tracked `hyperfine-results.json`, so a failed run replaces it with empty or partial data. I confirmed from hyperfine's upstream source that it empties export files at startup and rewrites them after each benchmark. The goal restatement matches the task. No build, test run, audit or targeted repro was run; the recorded results cover the change except for the JSON file.
