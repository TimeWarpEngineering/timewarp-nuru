# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 00387db9e7fc5010b370c3197f972b6a6bf0bbd9..06eb156e6de8cf04abec10fc3e1a69e89b6c1753
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:51

Violation, fixed. A call that connected while the server went idle was dropped without a `stopping` reply. The server now removes the socket path, accepts and answers every queued connection, then closes the listener. Unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:119

Violation, fixed. A `stopping` refusal no longer fails the call with 'Error: stopping'. With --daemon or autoStart the client probes again, starts a server if needed and resends once. Unchanged since round 3.

### M3 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-daemon-tests/daemon-01-server.cs:255

Violation, fixed. Tests cover concurrent clients across real idle shutdowns and an explicit stop during a partial request. Both run in the multi-mode CI assembly. Unchanged since round 3.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/served-apps.md:57

Opportunity, fixed. The served-apps page and the client Design region state the real retry rule, including a server that disappears between the ping and the connect. Unchanged since round 3.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:84

Opportunity, fixed. The changelog has the breaking entry and the Fixed entry for task 663. Unchanged since round 3.

### M6 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:102

Violation, fixed. When the connect fails after a successful ping and the client may start a server, it probes again, starts a replacement and retries once. Nothing was sent, so the retry is safe. The regression test now runs in CI through the M9 fix.

### M7 — Severity: suggestion — Status: fixed


Opportunity, fixed. `## Results` records daemon-01, 01b, 02, 03, 04, 05 and mcphost-01b as passing in fix pass 3. No product code has changed since then apart from the merge of origin/master that round 3 reviewed, and daemon-02 was run again in fix pass 4.

### M8 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-protocol.cs:20

Opportunity, fixed. The protocol Design region documents `notStarted` and `stopping`, both sides share one constant, and the retry failure message prints 'Error:' once. Unchanged since round 3.

### M9 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:56

Violation, fixed. The regression test for M6 is compiled out of the multi-mode assembly, and its file was missing from the standalone list, so CI never ran it. Commit 2bd2f9374 adds daemon-02-forwarding.cs to standaloneTests. The path resolves, the file is not also in CiTestExcludes so it runs once in this phase, and the runner builds the daemon project in Debug first. `## Results` records the file passing all 15 tests with the runner's settings, including Should_start_a_replacement_when_the_listener_disappears_after_ping.

## Reviewer notes

I reviewed the delta since round 3 (00387db9e to 06eb156e6). Outside the kanban folder it is one added line in tests/ci-standalone/run-standalone-tests.cs.

I read the whole runner, the start of daemon-02-forwarding.cs with its replacement-server entry point and the gated test, the daemon tests' build props, the CiTestExcludes entries and the launcher. The new path resolves to the right file, and the file is not listed twice. The runner's Design region already describes this kind of file: one that also runs in multi mode but gates single cases behind #if !JARIBU_MULTI. In the other daemon test files that guard wraps only the entry point, so no other daemon test case is hidden from CI.

The implementer's first local run failed on a stale Debug daemon DLL. The runner builds the daemon project in Debug before any test starts, so CI should not hit that.

The recorded results cover the change: a clean build, the forwarding file passing all 15 tests with the runner's settings, and an audit with no failures. A run of the whole standalone phase is not recorded and is left to CI.

The restated goal matches the task card, so there is no misread. M1 to M9 are fixed and there are no new findings.
