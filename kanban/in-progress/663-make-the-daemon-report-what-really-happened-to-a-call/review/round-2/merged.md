# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f5228c9c6d36523055aada45dca9874c5d0332e2..a7e5d98001637355833a6ba4f4251a7e0c9a68ce
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:51

Violation, fixed. A call that connected while the server went idle was dropped without a `stopping` reply. RunAsync now cancels, unlinks the socket path under the server lock, accepts and answers every queued connection, then closes the listener. An explicit stop gives a partly read request one second and then answers `stopping`. Confirmed with a targeted check against the real server (20 idle shutdowns, 4 clients): 6188 answered, 40 `stopping` replies, 0 connected requests without a reply. Round 1 measured 83 without a reply in 60 shutdowns.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:107

Violation, fixed. A `stopping` refusal no longer fails the call with 'Error: stopping'. With --daemon or autoStart the client probes again, starts a server if needed and resends once. If that also fails, Auto runs locally and Require returns NotStarted naming the app. A different-build refusal still fails. Should_retry_only_a_safe_shutdown_refusal covers Auto, Auto with AutoStart, and Require. The neighbouring path, where the connect itself fails, is M6.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-daemon-tests/daemon-01-server.cs:255

Violation, fixed. Should_answer_every_connected_client_across_idle_shutdown runs four concurrent clients across ten 100 ms idle shutdowns and requires a status or a `stopping` refusal for every connected request. Should_refuse_a_partial_request_on_explicit_stop makes the real server send `stopping` every time. Both are recorded in `## Results` and `### How to validate`.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/served-apps.md:57

Opportunity, fixed. The page and the client Design region now state the real rule: a `stopping` refusal is safe to run again, and a lost reply is never retried. The page also says that `serve --stop` exits 1 when the server still answers after ten seconds.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:84

Opportunity, fixed. The Unreleased section has a breaking entry for ForwardAsync and StopAsync with migration advice, and a Fixed entry for `stopping`, the `serve --stop` exit code and the server's standard error in launch failures. Both are tagged (663).

### M6 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:103

Violation. A --daemon call that arrives as the server goes idle still fails when the server finishes shutting down between the client's successful ping and its connect. Trigger (produced): PingAsync returns this build, the idle timer fires, the server unlinks and closes the socket, and TryConnectAsync returns null. The `socket is null` branch returns Unavailable at once, without the retry that a `stopping` reply gets. Impact: Require exits 1 with 'no <app> server answers', and never starts a new server although nothing was sent. AutoStart runs locally instead of starting a server. RR-hosts-05 asks that a late call can start a new server or run itself. Targeted check, run to see whether the real server reaches this path: `dotnet run idle-race.cs`, a throwaway program in /tmp using the real NuruDaemonServer with a 100 ms idle timeout, 20 shutdowns and 4 clients. After a good ping the next connect failed 18 times and got `stopping` 19 times, so this path is about as common as the one M2 fixed. Fix: when the connect fails, mayStart is true and retry is false, set retry and continue the loop, as for `stopping`; nothing was sent, so it is safe. Recurrence: a client test whose listener answers the ping, then unlinks and closes before the call. Assert that Require and AutoStart make a second probe and start attempt.

### M7 — Severity: suggestion — Status: open

- Axis: general

Opportunity. The recorded gates do not cover the final code for the other daemon tests. Trigger (produced): fix pass 2 rewrote the ForwardAsync loop and the server's shutdown and request-read path, but `## Results` lists only daemon-01-server.cs and daemon-01b-server-build-identity.cs as rerun. daemon-03-served-app.cs, the only test that starts a real detached server through --daemon, and daemon-04-concurrency.cs, which covers cancellation and idle behavior, were last recorded before that rewrite. Impact: a regression in the real launch path or in cancellation would not show in the record. Fix: after the M6 change, rerun daemon-01, 01b, 02, 03, 04 and 05 and mcphost-01b, and record the results under the new fix pass. Recurrence: none beyond review; CI runs the full suite.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-protocol.cs:24

Opportunity. Two small leftovers of the refusal reply. First, the protocol Design region lists every request and response field, but the error response is still shown as {"ok":false,"error":"..."}. It omits `notStarted` and does not say that the exact error text `stopping` now decides whether the client retries. That text is a bare literal in both the server session (line 159) and DecodeResult (line 175). Trigger (produced): someone rewords the server message, and the client silently stops retrying. Fix: document `notStarted` and `stopping` in the Design region and use one shared constant for the text. Second, Unavailable in nuru-daemon-client.cs:77 adds 'Error: the <app> server was shutting down. ' before messages that already start with 'Error:'. Trigger (produced): a --daemon retry whose new server fails to start prints 'Error: ... shutting down. Error: the <app> server exited with code ...'. Fix: drop the second 'Error:' when the prefix is added. Recurrence: the shared constant, plus an assertion on the retry failure text.

## Reviewer summary

I reviewed the round 2 fix delta (8e7b4a4c5, at branch tip a7e5d9800). All five round 1 findings are fixed. I found one new bug, one suggestion and one nit, so this needs another fix pass.

What is fixed:
- M1: the server now unlinks its socket, answers every queued connection with `stopping`, then closes. In my check, no connected request went unanswered.
- M2: a `stopping` reply now leads to one retry with --daemon or autoStart, and to a local run in Auto mode.
- M3, M4, M5: the idle-edge tests, documentation, client Design region and changelog are in place.

What is still wrong:
- M6 (bug): if the server finishes shutting down between the client's successful ping and its connect, `--daemon` exits 1 with 'no server answers'. It does not start a new server, although nothing was sent. In my check this happened 18 times, against 19 `stopping` replies at the same point.
- M7 (suggestion): the served-app and concurrency tests were not rerun after the fix pass rewrote the client and the server's shutdown path.
- M8 (nit): the wire format description omits `notStarted`, and the retry failure message prints 'Error:' twice.

I ran one targeted check, a throwaway program in /tmp using the real NuruDaemonServer: 20 idle shutdowns at a 100 ms timeout with 4 clients. Its early launches stalled because the probe lacked the source generator, so the server never started; that was a probe fault, not a product hang. I deleted the program and its temporary folders afterwards. Building it also refreshed the ignored Debug output of the source projects.

I did not run the build, test suite, audit or hooks, and relied on the record in work.md. The implementer's restated goal matches the task, so there is no misread to record. I edited no tracked files.

## Reviewer detail

fix pass needed for open findings M6, M7, M8
