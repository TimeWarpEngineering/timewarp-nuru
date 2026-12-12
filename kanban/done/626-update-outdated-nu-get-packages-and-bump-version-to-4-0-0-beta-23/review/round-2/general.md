# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta after round 1: `cadf8b69` (`source/timewarp-nuru/invocation/nuru-app.cli-run.cs`,
`tests/timewarp-nuru-tests/routing/routing-43-cli-failures.cs` comment, `changelog.md` Fixed bullet,
`task.md`), plus kanban-only commits `a812510b`, `20085c7f`, `3232953b` (task.md notes). The rest of the
431-line branch diff was reviewed clean in round 1 and has not changed since.

## Summary

PR #462 `test-multi` failed `CliFailure.Should_cancel_the_handler_token_on_ctrl_c` with
`ObjectDisposedException`. The fix pass traced it to a product race: `TryArm` called
`signalCancellationTokenSource.Cancel()` and then read `delayCancellationTokenSource.Token`. In that gap
a cooperating handler can finish, either inline inside `Cancel()` or on another pool thread, and the
`RunWithSignalsAsync` `finally` can cancel and dispose the delay source. The fix reads the delay token
before `Cancel()` and returns `true` if the source is already disposed. The test was kept: it is not
skipped, deleted, or loosened, and its assertion (`exitCode.ShouldBe(130)`) is the same. Risk is low.

## What was checked

- **Race closed.** After the change, `TryArm` touches no `delayCancellationTokenSource` member after
  `Cancel()`. It uses only the captured `CancellationToken`, and reading or using a token from a disposed
  source does not throw.
- **Captured token after teardown.** The `finally` always runs `CancelAsync()` before `Dispose()`, so a
  token captured before teardown is either live (the run is still going, so a later `CancelAsync` stops
  the delay) or already cancelled (`Task.Delay` returns cancelled at once). `CompleteAfterTimeoutAsync`
  catches both `OperationCanceledException` and `ObjectDisposedException`. The forced completion source
  cannot fire after the run ends, so no exit code leaks into a later run.
- **Early return when the source is disposed.** This happens only when the run has already reached
  `finally`. Returning `true` (signal handled) matches the armed state and is better than the old
  behavior, which threw out of the signal callback. Skipping `Cancel()` there is correct because the run
  is over.
- **Exit code.** `ObserveResultAsync` reads `signalCancellationTokenSource.IsCancellationRequested`.
  That is set before `Cancel()` runs any callback, so the inline-completion path still reports 130.
- **Posix path.** SIGINT, SIGQUIT, and SIGTERM call the same `TryArm` through `SignalRuns`, so the fix
  covers them too.
- **Design region.** It is updated with the reason (`Cancel()` runs registrations on the calling thread)
  and the invariant (capture the token before `Cancel()`), as the context-regions convention asks.
- **Test comment.** The statement that `Setup()` resets the static completion sources is true
  (`routing-43-cli-failures.cs:39-46`).
- **Changelog.** The bullet sits under `[Unreleased]` → `### Fixed` and cites task 626.
- **Recorded gates.** `### How to validate` records `./bin/dev build` passing, `routing-43` at 7/7
  (30 sequential reruns also 7/7), and `repl-42-ctrl-c-cancellation` at 6/6, which covers the other
  `SimulateCancelKeyPress` caller. CI `test-multi` reruns the multi-mode assembly where the race showed
  up. This covers the change.
- **Goal restatement against the task.** The restatement adds the fix-pass scope from the `## Session`
  CI-red note ("Do not skip or delete the test", fix the test or the product race). The fix matches.
  This is not a misread.

No command was run beyond read-only git and file reads.

## Issues

None.
