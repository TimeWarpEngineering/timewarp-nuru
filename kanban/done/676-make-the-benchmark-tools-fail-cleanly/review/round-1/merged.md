# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 081b29c9844894356c7473bccaf9c7f97f66e2f6..c4b80ba2d88f67c1502e6d560558c22e8668c6e4
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/benchmark-base-checkout.cs:81

Violation. A cancel during the checkout still leaves the worktree registered, which is the case RR-devcli-12 asks to fix. Trigger (produced: a cancel part way through a write): the caller's token fires while `git worktree add` is still writing files. Amuru 3.0.0-beta.18 kills the process at once on caller cancellation (its command-result.cs Design region: the forceful token fires "immediately when the caller cancels"), so git cannot run its own cleanup. Git holds `.git/worktrees/tree/locked` (reason `initializing`) until the add ends. DisposeAsync then runs `worktree remove --force` (line 119), which refuses a locked worktree, and `worktree prune` (line 134), which skips locked entries. Both failures are silent. Impact: the temp folder is deleted, but a locked entry stays in the repository's `git worktree list`, and later prunes do not clear it. Targeted check, run because the recorded smoke test cancels only after the add has completed: in a temp repository with a slow smudge filter I killed `git worktree add` with SIGKILL, then ran the same cleanup steps, moving the container folder aside instead of deleting it. `remove --force` exited 128 with "cannot remove a locked working tree, lock reason: initializing", prune exited 0, and the entry was still listed as locked. `git worktree remove --force --force` cleared it, both with the folder in place and after it was gone. Fix: pass `--force` twice in DisposeAsync, and update the Design region (lines 19-21) to say why and that CreateAsync also cleans up on failure or cancel. Recurrence: add a test to tests/timewarp-nuru-tests/devcli/benchmark-03-base-checkout.cs that cancels CreateAsync while the add is still checking out (for example with a slow smudge filter in the fixture), then asserts OperationCanceledException, no temp folder, and only the main worktree in `git worktree list`. No committed test covers cancellation now. Correct the cancellation smoke entry in `### How to validate` too.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: runfiles/aot-benchmark.cs:195

Violation. The script ignores hyperfine's exit code, so a failed benchmark run does not fail cleanly. `hyperfineCommandResult.RunAsync()` returns the exit code and does not throw on non-zero, because Amuru's default validation is None (command-options.cs at the beta.18 commit). Trigger (produced): hyperfine exits non-zero or is killed, for example on a full disk, an out-of-memory kill, or an option it rejects. Impact, read from the code: if no export was written, `File.ReadAllTextAsync` (line 196) throws an unhandled FileNotFoundException and the AOT compatibility and size report is lost; before this change that report was still written. If an empty or partial export exists, line 197 overwrites the tracked `hyperfine-results.md` with it, the report shows it as the full result, and the script exits 0. That hyperfine leaves a partial export on failure is a hypothesis: it is not installed here. To settle it, kill hyperfine during its second benchmark and look at the `--export-markdown` file. Fix: keep the exit code. When it is non-zero, or the export is missing, print an error with the code, call `GenerateReport()` without timings, set `Environment.ExitCode = 1`, and do not move the export over `hyperfine-results.md`. Recurrence: add a smoke case to `### How to validate` with a stub hyperfine that writes a partial export and exits 1, and one that exits 1 with no export. Expect a report without timings, an unchanged `hyperfine-results.md`, and exit code 1.

## Reviewer summary

I reviewed task 676 at c4b80ba2d: the diff to `aot-benchmark.cs` and `benchmark-base-checkout.cs`, their callers and tests, and the recorded results. Two bugs are open, so it needs a fix pass.

What works: a missing hyperfine no longer crashes the script, and the report no longer reads an old results file. A failed or cancelled checkout now goes through the shared cleanup.

M1: cancelling while git is still checking out files leaves a locked worktree entry in the repository. That is the case the card asks to fix. I reproduced it in a throwaway repository. The recorded smoke test missed it because it cancelled only after `git worktree add` had finished.

M2: the script ignores hyperfine's exit code. A failed run either crashes with a missing-file error and writes no report, or can publish incomplete timings as if they were complete. I found this by reading the code. Hyperfine is not installed here, so I did not test what it leaves behind when it fails partway.

I ran no build, test suite or audit; those rest on the implementer's record. The implementer's goal restatement matches the task, so there is no misread to record. I added a round 1 line to `## Results` in `work.md` and removed my temporary fixtures.

## Reviewer detail

fix pass needed for open findings M1, M2
