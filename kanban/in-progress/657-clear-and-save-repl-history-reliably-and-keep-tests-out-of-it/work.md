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
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 24df6a9e-ea48-49b6-bf58-f4100bcf6c7a, max-turns 120, artifacts verdict.json — 2026-12-27T01:16:51Z

- Fix pass 2, 2026-12-27. Rechecked the goal above and confirmed the session-scoped mutex, unconditional delete and undocumented test switch in round 1.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:39:44Z

- Fix pass 3, 2026-12-27. Rechecked the goal above. M5 concerns the cross-terminal history test gated by `#if !JARIBU_MULTI` and missing from the standalone CI list.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:45:23Z

- Resume, 2026-12-27. PR #489 passed CI after the timeout. Reconciled origin/master at 145cf23f0 with the task per the resume note. Kept the upstream parameter names and the isolated clear test. Rechecked the goal above and fixed a stale session skipping a repeated command after a second session cleared the file.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T03:45:57Z

## Results

The REPL now appends each accepted command before execution and deletes persisted history on clear. Startup keeps the most recent copy of each command up to the configured limit and replaces a trimmed file by renaming a private temporary file. A per-user mutex protects the read and replacement from competing writes across terminal sessions. Clearing before the first save is silent. Tests default to in-memory history. Consecutive repeats stay out of the in-memory list but each accepted command reaches disk even after another terminal clears the file.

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

#### Fix pass 2

- M1 and M2. Run `./bin/dev test tests/timewarp-nuru-tests/repl/repl-{04-history-persistence,24-custom-key-bindings}.cs`. Expect the Linux setsid child to observe the lock and clearing a missing folder to produce no warning or directory.
- `./bin/dev build` passed with zero warnings and errors.
- `tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed 11 tests on targeted retry after switching the child launch to Amuru and moving the thread-affinity note into Design.
- `tests/timewarp-nuru-tests/repl/repl-24-custom-key-bindings.cs` passed 26 tests.
- M3. Task 655 was running standalone REPL tests concurrently during the initial measurements. For example, repl-20 changed while this worktree ran only repl-04 and repl-24. Waited for that command to finish and took fresh snapshots before, between and after the following two commands using `find ~/.nuru/history -printf '%P\t%s\t%T@\n' | LC_ALL=C sort`. Both diffs were empty. All three snapshots of the directory and 46 entries had SHA-256 `e48e944a7edac179127c25c8c7c62b804693dce3f93eb946e76bf7282895d34d`.
- `NURU_CI_PHASE=multi ./bin/dev test tests/ci-tests/run-ci-tests.cs --filter-tag REPL --filter-tag Completion --filter-tag Help --filter-tag Routing` covered the combined assembly including the history default. 1,122 passed and three unrelated completion tests could not launch zsh.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-{49-nuru-r004-repl-default-route,75-consumer-surface-no-ivt}.cs` covered both files in the standalone CI list that use AddRepl or ReplOptions.
- `generator-49-nuru-r004-repl-default-route.cs` passed 10 tests.
- `generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
- `./bin/dev test tests/timewarp-nuru-tests/completion/completion-31-zsh-autoload.cs` passed all four tests including the three failures with a temporary checksum-verified Arch zsh package in bubblewrap and /dev available via --dev-bind.
- M4. ReplOptions Design documents the switch set by tests/Directory.Build.targets and the unchanged application default. Tests_disable_history_by_default passed in both hosts.
- `ganda repo audit --fix` passed 48 checks with zero failures. The two warnings concerned a task store lookup and unmatched written paths.

#### Fix pass 3

- M5. Smoke the standalone CI phase on Linux. Expect the runner to execute the cross-terminal mutex probe. The file remains in the combined assembly for its other cases.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-04-history-persistence.cs` passed all 11 tests, including `Should_share_history_mutex_across_terminal_sessions`.
- `tests/ci-standalone/run-standalone-tests.cs` is the CI suite driver with no `#if !JARIBU_MULTI` guard. CI runs the driver.
- `ganda repo audit --fix` passed 47 checks with zero failures. Three warnings covered an unusable claim worktree, a task store read failure and unmatched paths.

#### Resume after CI timeout

- Smoke by running the four files together with `./bin/dev test tests/timewarp-nuru-tests/repl/repl-{03-history-management,03b-history-security,04-history-persistence,41-lowsev-sweep}.cs`. Expect a repeat after another terminal clears history to recreate only that command. Expect no change under `~/.nuru/history`. The before and after hashes of names, sizes, modification and change times matched.
- `./bin/dev build` passed with zero warnings and errors.
- `repl-03-history-management.cs` passed 8 tests.
- `repl-03b-history-security.cs` passed 15 tests.
- `repl-04-history-persistence.cs` passed 11 tests.
- `repl-41-lowsev-sweep.cs` passed 5 tests.
- `tests/ci-standalone/run-standalone-tests.cs` has no standalone guard. CI runs the driver.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings covering another live task, a task store lookup and unmatched paths.

### Review

- Round 1 (effort 2, roster general) reviewed 63a02d47f: 4 open findings (2 bug, 1 suggestion, 1 nit). No disposition yet. A fix pass is needed for M1, M2, M3 and M4.
- The goal restatement matches the task. No misread recorded.
- Targeted checks: two small runfiles outside the repo tested the named mutex across `setsid` sessions (M1) and `File.Delete` under a missing folder (M2). No build, test or audit gate was run.
- Round 2 (effort 2, roster general) reviewed the fix delta 63a02d47f..dec63f984: M1, M2, M3 and M4 are fixed. One new open finding, M5 (bug): the cross-terminal mutex test is compiled out of the combined CI assembly and repl-04 is not in the standalone list, so CI never runs it. No disposition yet. A fix pass is needed for M5.
- Round 2 read the code and the recorded results only. No command was run to test a suspected bug, and no build, test or audit gate was run.
- Round 3 (effort 1, roster general) reviewed the fix delta dec63f984..746d3e8f7: M5 is fixed, because repl-04 is now in the standalone list. No new findings.
- Disposition: clean after 3 rounds. Final counts: 3 bug, 1 suggestion and 1 nit, all fixed; 0 open; 0 wontfix. The rounds are under `review/round-1/`, `review/round-2/` and `review/round-3/`.
- Fix pass 3 records repl-04 passing on its own. It does not record a run of the whole standalone driver with the new entry; the first such run is the CI `test-standalone` job. Round 3 ran no build, test or audit gate.
- Round 4 (effort 1, roster general) reviewed the resume delta 746d3e8f7..b5b83004b: the merge of origin/master at 145cf23f0 and the change that writes a repeated command to disk even when the in-memory list skips it. M1 to M5 stay fixed. No new findings. The goal restatement still matches the task.
- Disposition after round 4: clean. Final counts are unchanged: 3 bug, 1 suggestion and 1 nit, all fixed; 0 open; 0 wontfix. The round is under `review/round-4/`.
- Round 4 ran no build, test or audit gate. CI on PR #489 for the merge commit a6abbec76 was still pending when the round ended.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M5
- Round 3: Done
- Round 4: Done

## Parked

2026-12-27 at ci: PR #489 CI still pending after wait timeout; refusing merge.

No failing command output.
