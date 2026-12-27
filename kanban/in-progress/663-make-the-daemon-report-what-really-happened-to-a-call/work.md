## Goal (implementer restatement)

Make the daemon report what really happened to a call
- **RR-hosts-05:** A call that arrives as the server goes idle is cancelled or fails.
- **RR-hosts-07:** Constructed: one failed connection can stop the server or go unanswered.
- **RR-hosts-08:** Constructed: serve --stop says the server stopped when it still answers after 10 seconds.
- **RR-hosts-09:** A failed forward looks the same as a failed command.
- **RR-hosts-10:** The reason a background server failed to start is thrown away.
- **Confirm first:** hosts-08. `StopAsync` returns true when the server still answers after its deadline.
- Return closed results: for a forwarded call (run here, completed, not started, lost after sending) and for a stop (not running,
  stopped, still answering).
- Count a connection from accept. Make "go idle" and "take a call" one step under a lock, and answer a late call with `stopping`.
- Keep serving after one failed connection or malformed request. Add the child's error output to the launch failure message.
- **Done when** a loop of calls around a short idle timeout never loses a call without saying so.
- M9 — Run daemon-02-forwarding.cs in the standalone CI phase so the replacement test runs outside JARIBU_MULTI.

## Session

Fix pass 4 — M9 adds the forwarding runfile to standalone CI so the listener disappearance case runs on every standalone pass.

Fix pass 3 — M6–M8 cover a failed connect after a good ping, the full targeted daemon and MCP test set, the wire contract and retry diagnostics.

Fix pass 2 — M1–M5 cover queued connections, interrupted reads, safe retries, concurrent idle shutdown tests, served-app guidance and the changelog.

2026-12-28 — Confirmed RR-hosts-08 before editing. StopAsync returned true after ten seconds of successful pings and the CLI printed success. The listener closes before running calls finish. Confirmed the other four findings in the claimed tree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), audit deferred to verify — 2026-12-27T17:21:02Z
- Verify: merged origin/master (0cd9e00dd) after the source-file-line-cap refusal "source-file-line-cap" — 2026-12-27T17:21:46Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 64430fc7-998c-4f8e-9e04-cec57b6dda63, max-turns 120, artifacts verdict.json — 2026-12-27T17:25:12Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T17:31:36Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T17:50:08Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T17:53:35Z
- Conflict: verify found origin/master (c054ca6e5) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T17:50:14Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T17:58:48Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Blocked — open M6, M7, M8
- Round 3: Blocked — open M9
- Round 4: Done
## Notes

The forwarder now returns a non-null result. Custom forwarders should use `NuruForwardResult.RunHere()` for local execution. Client stop callers must handle `NuruDaemonStopResult` instead of a Boolean. The generated CLI still uses the existing int-returning stop route and nullable exit-code forwarding helper. Auto can execute locally after an explicit pre-execution refusal. An ambiguous disconnect never triggers a retry.

The first test run exposed existing TWA0023 lambda names in the daemon fixtures and CA2025 in the new stop test. Fixed those without suppressions. The sample build looked for a Debug build task after the Release build. The test now reports both output streams on build failure and passed with Configuration=Release.

## Results

The daemon counts accepted connections under the idle lock, removes the socket path and drains queued connections before closing the listener. It replies `stopping` to requests that cannot start. Auto can then run locally. After a shutdown refusal or a failed connection following a successful ping, AutoStart and Require probe for a replacement, start one if needed and retry once. A failed replacement launch reports the reason with one error prefix. A lost reply never triggers another attempt. Four concurrent clients exercised ten short idle shutdowns without losing a connected request. It continues serving after accept errors and malformed requests. Forwarding distinguishes local execution, command completion, safe refusal, and a lost reply. The CLI reports a server still answering after the stop deadline as a failure and includes the child's stderr when startup fails.

### Review disposition

Clean after 4 rounds with one general reviewer. All nine findings are fixed (M1, M2, M3, M6 and M9 bugs; M4, M5 and M7 suggestions; M8 nit). None are open or wontfix. The findings are in `review/round-1/` to `review/round-4/`, and `review/round-4/merged.md` has the final status.

### How to validate

Smoke — Run the targeted files below in one `Configuration=Release ./bin/dev test` invocation after building. The socket tests run four concurrent ping loops across ten 100 ms idle shutdowns, interrupt a partial request with an explicit stop, simulate replacement servers in all three forwarding configurations, send malformed requests, hold five partial calls across a 250 ms timeout, drop a reply, and keep a server answering for ten seconds. The sample tries to bind an occupied socket path.

Expect — Each connected ping receives a status or a safe stopping refusal. Explicit stop returns a stopping refusal for the partial request. A second shutdown returns RunHere for AutoStart and names the shutting-down app for Require. All five slow calls return 3 and the server then exits idle. A refusal, lost reply, and command exit 1 have distinct outcomes. A still-answering server returns CLI exit 1. Failed launch output includes the child's bind error.

Fix pass 4 (M9)

- Smoke — Run the forwarding file from its own directory after refreshing Debug project references, as standalone CI does. Expect the listener disappearance test to run and pass in both modes.
- `./bin/dev build` passed with zero warnings and errors.
- `DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1 BuildProjectReferences=false ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs` passed all 15 tests.
- `DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1 dotnet run --no-cache --file "$PWD/daemon-02-forwarding.cs" -p:BuildProjectReferences=false` passed all 15 tests, including `Should_start_a_replacement_when_the_listener_disappears_after_ping`. The first run used a Debug daemon DLL older than the retry fix and failed on the missing launch marker. Running the file in child mode with project references enabled refreshed Debug and returned 23.
- `tests/ci-standalone/run-standalone-tests.cs` is the CI driver and has no `#if !JARIBU_MULTI` guard. CI runs the entire list.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 32 unmatched paths.

Fix pass 3 ran all seven files together. The standalone forwarding runfile also acts as the replacement process, so its new launch test runs outside JARIBU_MULTI. Close the listener before delivering a successful ping reply and have the replacement record its launch and exit with code 23. Expect exactly one launch for each mode, RunHere for AutoStart and NotStarted with the child exit code and one error prefix for Require.

- `./bin/dev build` passed with zero warnings and errors.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01-server.cs` passed 12 tests.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01b-server-build-identity.cs` passed 14 tests.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs` passed 15 tests on rerun after handling a nullable ping line (CS8604).
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-03-served-app.cs` passed 1 test with a detached server.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-04-concurrency.cs` passed 6 tests.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-05-lazy-singletons.cs` passed 5 tests.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` passed 12 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 32 unmatched paths.

Fix pass 2 ran the two files together. After correcting TWA0023 in the second file, only that file needed another run.

- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 and TWA0053.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01-server.cs` passed 12 tests, including concurrent idle shutdown and explicit stop.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01b-server-build-identity.cs` passed 14 tests, including shutdown retry, fallback and lost reply.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings. No files changed.

Initial implementation gates

- `./bin/dev build` passed with zero warnings and errors after correcting naming, comment placement and braces.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01-server.cs` passed 9 tests.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01b-server-build-identity.cs` passed 13 tests.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs` passed 14 tests.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-03-served-app.cs` passed 1 test.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-04-concurrency.cs` passed 6 tests.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-05-lazy-singletons.cs` passed 5 tests.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` passed 10 tests.
- 2026-12-27T17:20:57Z — `ganda repo audit --fix` reported 46 passed checks and 3 warnings. Its only blocking check was source-file-line-cap. The unchanged shrink-only baseline retains ten entries removed on origin/master. Verify must reconcile the default branch and repeat the audit.

Conflict resolution against origin/master at c054ca6e5

- Smoke — Compare `git diff c054ca6e5 HEAD -- changelog.md` and run the two DevCli files below together.
- Expect — Only the two daemon entries are added. The REPL paste migration stays intact. Both classifiers exclude the changelog from code inputs.
- Kept the newer task record and review framework from the task branch, including round 2 and fix pass 3.
- `./bin/dev build` passed with zero warnings and errors.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed both files.
  - `pull-request-build-01-classifier.cs` passed 24 tests.
  - `green-key-01-rules.cs` passed 23 tests.
- `ganda repo audit --fix` passed 48 checks with no failures. Warnings covered one unreadable live task and 32 unmatched paths.
