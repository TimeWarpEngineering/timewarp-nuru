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

## Results

All four built-in profiles resolve handlers from the catalog through KeyBindingActionRegistry. The REPL lists the reader's effective bindings, including custom handlers and JSON overrides, while an explicit built-in name still shows the original catalog. ReplOptions accepts an IKeyBindingProfile instance and uses the KeyBindingProfileName enum for built-in selection. Callers assigning strings must switch to enum values.

### How to validate

- Smoke — Start a REPL with a JSON profile based on Default, override Ctrl+A with KillLineToRing and remove Home. Run `key-bindings` and `key-bindings --profile Default --key Ctrl+a`.
- Expect — The active listing shows KillLineToRing and omits Home. The explicit Default listing shows BeginningOfLine. Unregistered delegates appear as Custom.
- `./bin/dev build` passed after correcting two TWA0023 parameter names.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-{23,23b,24,46b,47}-*.cs` passed in one sequential run.
  - `repl-23-key-binding-profiles.cs` passed 7 tests.
  - `repl-23b-key-binding-profiles-shift-enter.cs` passed 5 tests.
  - `repl-24-custom-key-bindings.cs` passed 26 tests.
  - `repl-46b-key-binding-config-search.cs` passed 5 tests.
  - `repl-47-key-binding-catalog.cs` passed 17 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report mentions another live task, a task store read failure and 101 unmatched paths.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
