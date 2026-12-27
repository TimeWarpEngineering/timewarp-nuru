# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a7e5d98001637355833a6ba4f4251a7e0c9a68ce..00387db9e7fc5010b370c3197f972b6a6bf0bbd9
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:51

Violation, fixed. A call that connected while the server went idle was dropped without a `stopping` reply. RunAsync unlinks the socket path, accepts and answers every queued connection, then closes the listener. This round's delta changes only the shared constant on that path.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:119

Violation, fixed. A `stopping` refusal no longer fails the call with 'Error: stopping'. With --daemon or autoStart the client probes again, starts a server if needed and resends once. The rewrite from a retry flag to retryReason keeps that behavior and the limit of one retry.

### M3 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-daemon-tests/daemon-01-server.cs:255

Violation, fixed. Concurrent clients are tested across real idle shutdowns, and an explicit stop during a partial request is tested too. Both tests are in the multi-mode CI assembly and were rerun in fix pass 3.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/served-apps.md:57

Opportunity, fixed. The page and the client Design region state the real retry rule. This round adds the case where the server disappears between the ping and the connect, and the text matches the code.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:84

Opportunity, fixed. The breaking entry and the Fixed entry for 663 are present and survived the merge of origin/master, next to the REPL entry for 725.

### M6 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:102

Violation, fixed. When the connect fails after a successful ping and mayStart is true, ForwardAsync sets retryReason and loops once, so it probes again and starts a replacement. Nothing was sent, so the retry is safe. A second failure ends in RunHere for AutoStart or NotStarted for Require. Should_start_a_replacement_when_the_listener_disappears_after_ping closes the listener before it answers the ping and checks for exactly one launch in both modes. That CI does not run this test is M9.

### M7 — Severity: suggestion — Status: fixed


Opportunity, fixed. `## Results` records daemon-01, 01b, 02, 03, 04, 05 and mcphost-01b as passing under fix pass 3. The later merge of origin/master changed no file in the daemon, its tests or McpHost, so the record covers the final code.

### M8 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-protocol.cs:20

Opportunity, fixed. The protocol Design region documents `notStarted` and the exact text `stopping`. The server and DecodeResult share NuruDaemonProtocol.Stopping. Unavailable strips the inner 'Error: ' before adding the retry prefix, and the new test asserts that it does not appear twice.

### M9 — Severity: bug — Status: open

- Location: tests/ci-standalone/run-standalone-tests.cs:52

Violation: the regression test for M6 never runs in CI. Trigger (produced): Should_start_a_replacement_when_the_listener_disappears_after_ping in tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs:92 is inside #if !JARIBU_MULTI, so the multi-mode assembly compiles it out. The standalone phase runs only the CiTestExcludes files plus the explicit standaloneTests list, and daemon-02-forwarding.cs is in neither. The runner's Design region (line 17) says that list holds the files that 'also run in multi mode but gate individual cases behind #if !JARIBU_MULTI', which is this case. Impact: if the retry after a failed connect breaks again, CI stays green, and only someone running this file by hand would notice. Fix: add Path.Combine(ciDir, "..", "timewarp-nuru-daemon-tests", "daemon-02-forwarding.cs") to standaloneTests, run that file as the standalone phase does, and record it in `## Results`. The runner already builds the daemon project first. Recurrence: a proposed check that a test file with a test case inside #if !JARIBU_MULTI is listed in CiTestExcludes or standaloneTests.

## Reviewer notes

I reviewed the delta since round 2: fix commit 2f06d3577 and the merge 12505d2d6, at tip 00387db9e. I read the full client, launcher and server session code, the changed part of the protocol, the new test, both CI test runners' file selection, the served-apps page, the changelog and the updated record in work.md.

Client loop: I traced each path through ForwardAsync. Every path returns or sets retryReason, and a set retryReason stops a second retry, so the loop runs at most twice. A lost reply still returns LostAfterSending and is never retried. A different-build refusal still fails when mayStart is true. Auto without autoStart runs locally after a failed connect.

Protocol and messages: the shared constant is used on both sides, and the retry messages carry one 'Error:' prefix.

Merge: the only product conflict was in changelog.md and it keeps both sides. No daemon, daemon test or McpHost file changed after the fix pass 3 test runs.

Tests: the new test forces the right order of events by closing the listener before it answers the ping, and it covers Require and AutoStart. CI does not run it, because the file is missing from the standalone runner's list. That is M9, the only open finding.

The restated goal matches the task card, so there is no misread.
