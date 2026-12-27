# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 00387db9e7fc5010b370c3197f972b6a6bf0bbd9..06eb156e6de8cf04abec10fc3e1a69e89b6c1753
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:51

Violation, fixed. A call that connected while the server went idle was dropped without a `stopping` reply. The server now removes the socket path, accepts and answers every queued connection, then closes the listener. Unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:119

Violation, fixed. A `stopping` refusal no longer fails the call with 'Error: stopping'. With --daemon or autoStart the client probes again, starts a server if needed and resends once. Unchanged since round 3.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-daemon-tests/daemon-01-server.cs:255

Violation, fixed. Tests cover concurrent clients across real idle shutdowns and an explicit stop during a partial request. Both run in the multi-mode CI assembly. Unchanged since round 3.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/served-apps.md:57

Opportunity, fixed. The served-apps page and the client Design region state the real retry rule, including a server that disappears between the ping and the connect. Unchanged since round 3.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:84

Opportunity, fixed. The changelog has the breaking entry and the Fixed entry for task 663. Unchanged since round 3.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:102

Violation, fixed. When the connect fails after a successful ping and the client may start a server, it probes again, starts a replacement and retries once. Nothing was sent, so the retry is safe. The regression test now runs in CI through the M9 fix.

### M7 — Severity: suggestion — Status: fixed

- Axis: general

Opportunity, fixed. `## Results` records daemon-01, 01b, 02, 03, 04, 05 and mcphost-01b as passing in fix pass 3. No product code has changed since then apart from the merge of origin/master that round 3 reviewed, and daemon-02 was run again in fix pass 4.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-protocol.cs:20

Opportunity, fixed. The protocol Design region documents `notStarted` and `stopping`, both sides share one constant, and the retry failure message prints 'Error:' once. Unchanged since round 3.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:56

Violation, fixed. The regression test for M6 is compiled out of the multi-mode assembly, and its file was missing from the standalone list, so CI never ran it. Commit 2bd2f9374 adds daemon-02-forwarding.cs to standaloneTests. The path resolves, the file is not also in CiTestExcludes so it runs once in this phase, and the runner builds the daemon project in Debug first. `## Results` records the file passing all 15 tests with the runner's settings, including Should_start_a_replacement_when_the_listener_disappears_after_ping.

## Reviewer summary

Round 4 is clean: M9 is fixed, I found nothing new, and all nine findings are now closed.

The only product change since round 3 is one line in tests/ci-standalone/run-standalone-tests.cs (commit 2bd2f9374). It adds daemon-02-forwarding.cs to the files the standalone CI phase runs, so the test for a server that disappears after a successful ping now runs in CI. The runner builds the daemon project in Debug before it starts the tests, so CI should not hit the stale Debug DLL that failed the implementer's first local run.

work.md records a clean build, the forwarding file passing all 15 tests when run with the runner's settings, and an audit with no failures. It does not record a run of the whole standalone phase; that is left to CI.

I reviewed by reading the code and that record. I ran no build, tests, audit, hooks or targeted check. The restated goal matches the task, so there is no misread to record. The two newer commits on origin/master touch only kanban files.

I added a "Review disposition" section to Results in work.md and left it unstaged for the host.
