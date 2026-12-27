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

- 2026-12-27, M4. The old banner assertion pinned a command that requires an application route. The default hint must work with generated help.

- 2026-12-27, integrated origin/master at c837e6a84. Kept the active profile description and typed key binding example alongside the corrected application help instructions.

- 2026-12-27, fix pass for M1 (bound flags), M2 (release note), and M3 (REPL help guide).

- 2026-12-27, implementer in the claimed task 707 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:54:50Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 41fe7018-f1cf-4c1c-8cd5-98568fe37e56, max-turns 80, artifacts verdict.json — 2026-12-27T12:58:08Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:01:40Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:05:04Z
- Conflict: verify found origin/master (c837e6a84) conflicting in documentation/user/guides/using-repl-mode.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T13:01:45Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:10:26Z

## Results

NURU_R006 warns at the route declaration when a built-in REPL command intercepts a route or alias. Built-ins retain precedence, and command-line dispatch stays available. The custom-keys sample uses `recent` so its optional count works with or without an argument. The warning covers handler-bound boolean flags that users can omit. The changelog explains how to resolve the warning, and the default banner, guide, options reference and Aspire sample direct users to `--help`. Generated REPL help omits `help` because the session does not handle it.

### How to validate

- Smoke — Enable the REPL with automatic startup disabled. Register `history {count:int?}`, a `q` alias, `key-bindings show`, and `clear cache`. Enable the REPL command list in CLI help.
- Expect — The first three spellings warn and generation continues. `clear cache` stays reachable. The built-in list includes `key-bindings` and omits `help`. Without the REPL, `history` produces no warning.
- Smoke — Add `clear --force` with a `bool force` handler and `cls --all` with a parameterless handler.
- Expect — Only `clear --force` warns among these two routes because bare `clear` matches it.
- `./bin/dev build` passed on the initial, fix, conflict resolution and M4 passes.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs` passed all 12 tests on all three passes, after correcting a TWA0023 parameter name on the initial pass and including the extended flag cases on the fix pass.
- The conflict resolution pass ran all three files in one `./bin/dev test` invocation.
- Smoke — Start a default REPL with a registered command and no literal `help` route. Enter the advertised `--help`, then `exit`.
- Expect — The command list includes the registered command and the session exits cleanly.
- M4 ran both files together with `./bin/dev test tests/timewarp-nuru-tests/repl/repl-01-session-lifecycle.cs tests/timewarp-nuru-tests/repl/repl-09-builtin-commands.cs`.
- `tests/timewarp-nuru-tests/repl/repl-01-session-lifecycle.cs` passed all 11 tests, including the banner and the `greet` listing.
- `tests/timewarp-nuru-tests/repl/repl-09-builtin-commands.cs` passed all 8 tests on the conflict resolution and M4 passes. M4 checks the `status` listing.
- `tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs` passed all 17 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures on the first three passes. The fix and conflict resolution passes reported three notices covering tasks 705 and 706, a live-task store read failure, and unmatched paths. M4 passed 48 checks with zero failures and two warnings (one live-task store read failure and 101 unmatched paths).

### Review disposition

- Disposition: clean after 3 rounds, with one general reviewer each round.
- Final counts: 1 bug and 3 suggestions, all fixed. Nothing is open or wontfix.
- Records: `review/review-framework.md` and `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4
- Round 3: Done
- M4 addressed in the banner, examples, HelpOptions design notes and REPL tests. The options sample keeps its own literal `help` route.
