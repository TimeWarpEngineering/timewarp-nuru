## Goal (implementer restatement)

Keep key bindings in one table.
- RR-repl-11. List the resolved profile's own bindings, including a custom profile.
- RR-repl-15. One table of profile, chord and action name. Profiles get their handlers through the existing `KeyBindingActionRegistry`. The listing reads the same table, for custom profiles too. The parity test goes away.
- RR-repl-18. Type the property as `IKeyBindingProfile?`. Replace the name with an enum of the four built-in profiles, or keep only the instance.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Task 704 in the claimed worktree. Confirmed the four handler dictionaries duplicate the catalog, the command looks up only a name, and startup accepts an object and string.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:28:20Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9cd2975d-c691-4e2f-afde-a8c29e995968, max-turns 120, artifacts verdict.json — 2026-12-27T12:30:36Z

- Fix pass 2 addresses redirected input with malformed configuration, registry description coverage, migration guidance and KillLineToRing wording (M1–M4).
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:35:00Z

- Verification found competing changelog entries. Integrated origin/master (3e44b72ba), kept both migration notices and retained the newer task log.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:38:55Z
- Conflict: verify found origin/master (3e44b72ba) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T12:35:07Z

## Results

All four built-in profiles resolve handlers from the catalog through KeyBindingActionRegistry. The REPL lists the reader's effective bindings, including custom handlers and JSON overrides, while an explicit built-in name still shows the original catalog. ReplOptions accepts an IKeyBindingProfile instance and uses the KeyBindingProfileName enum for built-in selection. The changelog explains how to migrate string assignments and loader calls. A malformed configuration now reports an error without ending a piped session. The catalog checks every registered action for a description, and KillLineToRing explains which text it deletes and saves.

### How to validate

- Smoke — Start a REPL with a JSON profile based on Default, override Ctrl+A with KillLineToRing and remove Home. Run `key-bindings` and `key-bindings --profile Default --key Ctrl+a`.
- Expect — The active listing shows KillLineToRing and omits Home. The explicit Default listing shows BeginningOfLine. Unregistered delegates appear as Custom.
- Smoke — With `NURU_KEYBINDINGS` pointing to malformed JSON, pipe `key-bindings`, `key-bindings --nope`, `key-bindings --profile Default` and `exit` into the REPL.
- Expect — The error stream shows the config path and usage. Standard output lists Default and prints Goodbye! The process exits with code 0.
- `./bin/dev build` passed on fix pass 2.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-{23,23b,24,46b,47,49}-*.cs` passed in one sequential run.
  - `repl-23-key-binding-profiles.cs` passed 11 tests.
  - `repl-23b-key-binding-profiles-shift-enter.cs` passed 5 tests.
  - `repl-24-custom-key-bindings.cs` passed 26 tests.
  - `repl-46b-key-binding-config-search.cs` passed 5 tests.
  - `repl-47-key-binding-catalog.cs` passed 17 tests.
  - `repl-49-redirected-input.cs` passed 7 tests.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 2 warnings. A store read failed for one live task and 101 paths were unmatched.

#### Conflict resolution against 3e44b72ba

- `./bin/dev build` passed after integrating master.
- Smoke — Compare the resolved changelog with both parents and run `git diff --cached --check origin/master`.
- Expect — Passed. The task 704 entry appears once above task 703 under Unreleased → Changed. Removing that line reproduces the upstream changelog exactly. No test file covers the changelog text or was changed by the resolution.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 101 unmatched paths.

### Review disposition

- Two rounds with the general reviewer. Round 1 ran at effort 2 and round 2 at effort 3.
- Final counts: 1 bug, 2 suggestions and 1 nit, all fixed (M1–M4). None open, none wontfix.
- Disposition: clean.
- Records are `review/review-framework.md`, `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
