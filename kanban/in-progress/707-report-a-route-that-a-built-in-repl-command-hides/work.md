## Goal (implementer restatement)

- Report a route that a built-in REPL command hides.
- RR-repl-09: Built-in REPL commands hide an app's own routes, with no warning.
- Add the check to the existing REPL validator.
- Rename the sample route `history`.
- That the built-in command wins is the Design and stays.
- Remove `help` from the list of built-in commands, or handle it.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27, implementer in the claimed task 707 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:54:50Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 41fe7018-f1cf-4c1c-8cd5-98568fe37e56, max-turns 80, artifacts verdict.json — 2026-12-27T12:58:08Z

## Results

NURU_R006 warns at the route declaration when a built-in REPL command intercepts a route or alias. Built-ins retain precedence, and command-line dispatch stays available. The custom-keys sample uses `recent` so its optional count works with or without an argument. Generated REPL help omits `help` because the session does not handle it.

### How to validate

- Smoke — Enable the REPL with automatic startup disabled. Register `history {count:int?}`, a `q` alias, `key-bindings show`, and `clear cache`. Enable the REPL command list in CLI help.
- Expect — The first three spellings warn and generation continues. `clear cache` stays reachable. The built-in list includes `key-bindings` and omits `help`. Without the REPL, `history` produces no warning.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs` passed all 12 tests after correcting a TWA0023 parameter name in the new test.
- `ganda repo audit --fix` passed 47 checks with zero failures. The three notices covered task 706, a live-task store read failure, and unmatched paths.

## Review

- Round 1: Blocked — open M1, M2, M3
