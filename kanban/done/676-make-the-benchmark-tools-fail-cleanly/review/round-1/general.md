# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 081b29c9844894356c7473bccaf9c7f97f66e2f6..c4b80ba2d88f67c1502e6d560558c22e8668c6e4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-devcli/content/any/services/benchmark-base-checkout.cs:81

Violation. A cancel during the checkout still leaves the worktree registered, which is the case RR-devcli-12 asks to fix. Trigger (produced: a cancel part way through a write): the caller's token fires while `git worktree add` is still writing files. Amuru 3.0.0-beta.18 kills the process at once on caller cancellation (its command-result.cs Design region: the forceful token fires "immediately when the caller cancels"), so git cannot run its own cleanup. Git holds `.git/worktrees/tree/locked` (reason `initializing`) until the add ends. DisposeAsync then runs `worktree remove --force` (line 119), which refuses a locked worktree, and `worktree prune` (line 134), which skips locked entries. Both failures are silent. Impact: the temp folder is deleted, but a locked entry stays in the repository's `git worktree list`, and later prunes do not clear it. Targeted check, run because the recorded smoke test cancels only after the add has completed: in a temp repository with a slow smudge filter I killed `git worktree add` with SIGKILL, then ran the same cleanup steps, moving the container folder aside instead of deleting it. `remove --force` exited 128 with "cannot remove a locked working tree, lock reason: initializing", prune exited 0, and the entry was still listed as locked. `git worktree remove --force --force` cleared it, both with the folder in place and after it was gone. Fix: pass `--force` twice in DisposeAsync, and update the Design region (lines 19-21) to say why and that CreateAsync also cleans up on failure or cancel. Recurrence: add a test to tests/timewarp-nuru-tests/devcli/benchmark-03-base-checkout.cs that cancels CreateAsync while the add is still checking out (for example with a slow smudge filter in the fixture), then asserts OperationCanceledException, no temp folder, and only the main worktree in `git worktree list`. No committed test covers cancellation now. Correct the cancellation smoke entry in `### How to validate` too.

### M2 — Severity: bug — Status: open

- Location: runfiles/aot-benchmark.cs:195

Violation. The script ignores hyperfine's exit code, so a failed benchmark run does not fail cleanly. `hyperfineCommandResult.RunAsync()` returns the exit code and does not throw on non-zero, because Amuru's default validation is None (command-options.cs at the beta.18 commit). Trigger (produced): hyperfine exits non-zero or is killed, for example on a full disk, an out-of-memory kill, or an option it rejects. Impact, read from the code: if no export was written, `File.ReadAllTextAsync` (line 196) throws an unhandled FileNotFoundException and the AOT compatibility and size report is lost; before this change that report was still written. If an empty or partial export exists, line 197 overwrites the tracked `hyperfine-results.md` with it, the report shows it as the full result, and the script exits 0. That hyperfine leaves a partial export on failure is a hypothesis: it is not installed here. To settle it, kill hyperfine during its second benchmark and look at the `--export-markdown` file. Fix: keep the exit code. When it is non-zero, or the export is missing, print an error with the code, call `GenerateReport()` without timings, set `Environment.ExitCode = 1`, and do not move the export over `hyperfine-results.md`. Recurrence: add a smoke case to `### How to validate` with a stub hyperfine that writes a partial export and exits 1, and one that exits 1 with no export. Expect a report without timings, an unchanged `hyperfine-results.md`, and exit code 1.

## Reviewer notes

Reviewed the diff from the merge base with origin/master to c4b80ba2d: runfiles/aot-benchmark.cs and benchmark-base-checkout.cs, plus the caller (benchmark-run-command.cs), the existing checkout tests, the Amuru 3.0.0-beta.18 source for cancellation and exit-code behaviour, the task 643 disposition for both findings, and the Results record.

RR-package-05: the PATH check through `type -P` stops the crash when hyperfine is missing. GenerateReport now takes this run's Markdown instead of testing for a file, so old timings cannot reach the report. Skipping timings when hyperfine is missing agrees with the file's Design region. The added TimeWarp.Amuru.Tools reference has a central version and is recorded as needed for DotNet.Publish to compile. The remaining gap is a hyperfine run that starts and fails (M2).

RR-devcli-12: the try/catch has the shape the card asked for, runs cleanup without the cancelled token, and rethrows the original error. The cleanup itself fails when git is killed part way through the checkout, because the new worktree is still locked (M1, reproduced in a temp repository). No committed test covers cancellation, and the recorded smoke test covers only a cancel after the add completed.

The goal restatement matches the task. The change stays within what the card names. Conclusion: two open bugs, fix pass needed.
