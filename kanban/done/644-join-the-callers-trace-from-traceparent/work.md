## Goal (implementer restatement)

Join the caller's trace from TRACEPARENT
- Read `TRACEPARENT` in Nuru's telemetry and pass the parsed parent to `StartActivity`. Write to no private field
- Ignore a missing or malformed value
- Tests: a valid parent, none, and a malformed one
- Describe it in the telemetry documentation
- List the repositories that have a copy (`incoming-trace-context.cs`) in `work.md`. Deleting those copies is not part of this task

## Session

2026-12-26 — Implementing task 644 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-25T17:11:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f063d0d9-c9dd-4cbe-928b-6d7adc2c9fd2, max-turns 80, artifacts verdict.json — 2026-12-25T17:13:16Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T17:16:55Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The local master checkouts have 12 tracked copies of `tools/dev-cli/endpoints/incoming-trace-context.cs`. All remain in place.

- timewarp-amuru
- timewarp-flow
- timewarp-ganda
- timewarp-jaribu
- timewarp-mediator
- timewarp-nuru
- timewarp-pele
- timewarp-software
- timewarp-source-generators
- timewarp-state
- timewarp-taratibu
- timewarp-terminal

## Results

Nuru command spans now join the calling process's W3C trace through `TRACEPARENT` and optional `TRACESTATE` when no local activity is active. Nuru passes the remote context directly to `StartActivity` without writing private fields. Missing or malformed parents leave the command free to start a new trace.

### How to validate

- Smoke — Run the command span tests below with their valid, missing, malformed and zero-span-ID parents. Also run with a host activity and a valid TRACEPARENT from another trace.
- Expect — The valid command inherits the remote trace ID, parent span ID and trace state. Invalid and missing parents produce root spans. The command keeps the host trace ID and uses the host span ID as its parent.
- `./bin/dev build` passed on the implementation and fix pass.
- `./bin/dev test tests/timewarp-nuru-tests/telemetry/telemetry-05-use-telemetry-command-spans.cs` passed all 10 tests on both passes, including the strengthened host precedence test on the fix pass.
- `ganda repo audit --fix` passed 44 checks with 0 failures and 2 warnings on both passes. Task 643 remains in its own worktree and the live-task check could not read one store entry.

### Review

- Round 1 (effort 1, `general`), reviewed at `ca52957ab`: 0 bugs, 2 suggestions open (M1 changelog entry, M2 test for ambient activity over `TRACEPARENT`). No disposition yet; a fix pass is needed. Findings are under `review/round-1/`.
- Fix pass 2 addressed M1 in Unreleased and M2 by setting a competing remote parent in the ambient activity test and restoring the environment in finally.
- Round 2 (effort 1, `general`), reviewed the fix delta at `739e573dc`: M1 and M2 fixed, no new findings. Final counts: 2 suggestions fixed, 0 open, 0 wontfix. Disposition: clean. Findings are under `review/round-2/`.
