# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a7e5d98001637355833a6ba4f4251a7e0c9a68ce..00387db9e7fc5010b370c3197f972b6a6bf0bbd9
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 4 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:51

Violation, fixed. A call that connected while the server went idle was dropped without a `stopping` reply. RunAsync unlinks the socket path, accepts and answers every queued connection, then closes the listener. This round's delta changes only the shared constant on that path.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:119

Violation, fixed. A `stopping` refusal no longer fails the call with 'Error: stopping'. With --daemon or autoStart the client probes again, starts a server if needed and resends once. The rewrite from a retry flag to retryReason keeps that behavior and the limit of one retry.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-daemon-tests/daemon-01-server.cs:255

Violation, fixed. Concurrent clients are tested across real idle shutdowns, and an explicit stop during a partial request is tested too. Both tests are in the multi-mode CI assembly and were rerun in fix pass 3.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/served-apps.md:57

Opportunity, fixed. The page and the client Design region state the real retry rule. This round adds the case where the server disappears between the ping and the connect, and the text matches the code.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:84

Opportunity, fixed. The breaking entry and the Fixed entry for 663 are present and survived the merge of origin/master, next to the REPL entry for 725.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:102

Violation, fixed. When the connect fails after a successful ping and mayStart is true, ForwardAsync sets retryReason and loops once, so it probes again and starts a replacement. Nothing was sent, so the retry is safe. A second failure ends in RunHere for AutoStart or NotStarted for Require. Should_start_a_replacement_when_the_listener_disappears_after_ping closes the listener before it answers the ping and checks for exactly one launch in both modes. That CI does not run this test is M9.

### M7 — Severity: suggestion — Status: fixed

- Axis: general

Opportunity, fixed. `## Results` records daemon-01, 01b, 02, 03, 04, 05 and mcphost-01b as passing under fix pass 3. The later merge of origin/master changed no file in the daemon, its tests or McpHost, so the record covers the final code.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-protocol.cs:20

Opportunity, fixed. The protocol Design region documents `notStarted` and the exact text `stopping`. The server and DecodeResult share NuruDaemonProtocol.Stopping. Unavailable strips the inner 'Error: ' before adding the retry prefix, and the new test asserts that it does not appear twice.

### M9 — Severity: bug — Status: open

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:52

Violation: the regression test for M6 never runs in CI. Trigger (produced): Should_start_a_replacement_when_the_listener_disappears_after_ping in tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs:92 is inside #if !JARIBU_MULTI, so the multi-mode assembly compiles it out. The standalone phase runs only the CiTestExcludes files plus the explicit standaloneTests list, and daemon-02-forwarding.cs is in neither. The runner's Design region (line 17) says that list holds the files that 'also run in multi mode but gate individual cases behind #if !JARIBU_MULTI', which is this case. Impact: if the retry after a failed connect breaks again, CI stays green, and only someone running this file by hand would notice. Fix: add Path.Combine(ciDir, "..", "timewarp-nuru-daemon-tests", "daemon-02-forwarding.cs") to standaloneTests, run that file as the standalone phase does, and record it in `## Results`. The runner already builds the daemon project first. Recurrence: a proposed check that a test file with a test case inside #if !JARIBU_MULTI is listed in CiTestExcludes or standaloneTests.

## Reviewer summary

I reviewed the round 3 delta: fix commit 2f06d3577 and the merge of origin/master (12505d2d6), at branch tip 00387db9e. M1 to M8 are all fixed. I found one new bug, so this needs one more small fix pass.

What is fixed:
- M6: when the connect fails after a good ping, a client using --daemon or autoStart now probes again, starts a replacement and retries once. Nothing had been sent at that point, so the retry is safe.
- M7: `work.md` records all six daemon test files and mcphost-01b as rerun in fix pass 3. The merge that followed did not touch the daemon, its tests or McpHost.
- M8: the wire format comment now covers `notStarted` and `stopping`, both sides use one shared constant, and the retry failure message prints 'Error:' once.

What is still wrong:
- M9 (bug): CI never runs the new test for M6. The test is compiled out of the multi-mode run, and its file is missing from the list in `tests/ci-standalone/run-standalone-tests.cs`. The fix is one line in that list, plus a recorded run.

The merge is clean. The only conflict was in `changelog.md`, and both the daemon and REPL entries were kept. Origin/master is one commit ahead of this branch, and its subject says it is a kanban update for this task.

I reviewed by reading the code and the record in `work.md`. I ran no build, tests, audit, hooks or targeted check. The implementer's restated goal matches the task, so there is no misread to record. I edited no files.

## Reviewer detail

fix pass needed for open findings M9
