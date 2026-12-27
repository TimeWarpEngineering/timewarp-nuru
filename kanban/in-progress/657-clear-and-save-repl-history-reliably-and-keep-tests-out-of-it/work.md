## Goal (implementer restatement)

- Clear and save REPL history reliably, and keep tests out of it.
- RR-repl-05: `clear-history` deletes the file as well. Delete the file in Clear.
- RR-repl-06: Append each command when it is accepted. Trim on load, keep the last copy of a repeated command, and write the trimmed file under a temporary name and rename it.
- RR-x-05: Give tests one shared default that does not use the real history folder. Turn persistence off or use a temporary folder.
- Done when a killed process keeps its last command, a cleared history stays cleared, and a test run leaves `~/.nuru/history` unchanged.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Task 657 implementer, 2026-12-27. Confirmed Clear only cleared memory, Dispose saved on exit, and Save rewrote in place keeping the first copy.

The default-location test explicitly enabled persistence under the developer profile. The shared test runtime switch now disables the default in standalone and combined tests. Persistence tests opt in with temporary paths. The initial build flagged comment placement and naming. Two runfiles required parameter naming and array assertion fixes.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:14:18Z

## Results

The REPL now appends each accepted command before execution and deletes persisted history on clear. Startup keeps the most recent copy of each command up to the configured limit and replaces a trimmed file by renaming a private temporary file. A per-user mutex protects the read and replacement from competing writes. Tests default to in-memory history.

### How to validate

- Smoke with the fluent REPL sample under a temporary HOME. Enter `greet Durable`, kill the process with SIGKILL at the next prompt, restart, run `history`, then `clear-history` and exit. Restart again and run `history`.
- Expect the first restart to list the command and the second to report no commands with the history file absent. Verified both restarts.
- `./bin/dev build` passed with zero warnings and errors after analyzer fixes.
- `./bin/dev test` ran the three changed files in sequence. The two corrected files passed together on retry.
- `tests/timewarp-nuru-tests/repl/repl-03b-history-security.cs` passed 15 tests.
- `tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed 9 tests.
- `tests/timewarp-nuru-tests/repl/repl-41-lowsev-sweep.cs` passed 5 tests.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-24-custom-key-bindings.cs` passed 26 tests. An earlier metadata snapshot spanning the build showed a timestamp change for this unrelated runfile's empty history file. The isolated run left all names, sizes, modification times and change times under `~/.nuru/history` unchanged.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings (other live work, task store lookup and unmatched written paths).
