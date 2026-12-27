# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f5228c9c6d36523055aada45dca9874c5d0332e2..a7e5d98001637355833a6ba4f4251a7e0c9a68ce
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:51

Violation, fixed. A call that connected while the server went idle was dropped without a `stopping` reply. RunAsync now cancels, unlinks the socket path under the server lock, accepts and answers every queued connection, then closes the listener. An explicit stop gives a partly read request one second and then answers `stopping`. Confirmed with a targeted check against the real server (20 idle shutdowns, 4 clients): 6188 answered, 40 `stopping` replies, 0 connected requests without a reply. Round 1 measured 83 without a reply in 60 shutdowns.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:107

Violation, fixed. A `stopping` refusal no longer fails the call with 'Error: stopping'. With --daemon or autoStart the client probes again, starts a server if needed and resends once. If that also fails, Auto runs locally and Require returns NotStarted naming the app. A different-build refusal still fails. Should_retry_only_a_safe_shutdown_refusal covers Auto, Auto with AutoStart, and Require. The neighbouring path, where the connect itself fails, is M6.

### M3 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-daemon-tests/daemon-01-server.cs:255

Violation, fixed. Should_answer_every_connected_client_across_idle_shutdown runs four concurrent clients across ten 100 ms idle shutdowns and requires a status or a `stopping` refusal for every connected request. Should_refuse_a_partial_request_on_explicit_stop makes the real server send `stopping` every time. Both are recorded in `## Results` and `### How to validate`.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/served-apps.md:57

Opportunity, fixed. The page and the client Design region now state the real rule: a `stopping` refusal is safe to run again, and a lost reply is never retried. The page also says that `serve --stop` exits 1 when the server still answers after ten seconds.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:84

Opportunity, fixed. The Unreleased section has a breaking entry for ForwardAsync and StopAsync with migration advice, and a Fixed entry for `stopping`, the `serve --stop` exit code and the server's standard error in launch failures. Both are tagged (663).

### M6 — Severity: bug — Status: open

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:103

Violation. A --daemon call that arrives as the server goes idle still fails when the server finishes shutting down between the client's successful ping and its connect. Trigger (produced): PingAsync returns this build, the idle timer fires, the server unlinks and closes the socket, and TryConnectAsync returns null. The `socket is null` branch returns Unavailable at once, without the retry that a `stopping` reply gets. Impact: Require exits 1 with 'no <app> server answers', and never starts a new server although nothing was sent. AutoStart runs locally instead of starting a server. RR-hosts-05 asks that a late call can start a new server or run itself. Targeted check, run to see whether the real server reaches this path: `dotnet run idle-race.cs`, a throwaway program in /tmp using the real NuruDaemonServer with a 100 ms idle timeout, 20 shutdowns and 4 clients. After a good ping the next connect failed 18 times and got `stopping` 19 times, so this path is about as common as the one M2 fixed. Fix: when the connect fails, mayStart is true and retry is false, set retry and continue the loop, as for `stopping`; nothing was sent, so it is safe. Recurrence: a client test whose listener answers the ping, then unlinks and closes before the call. Assert that Require and AutoStart make a second probe and start attempt.

### M7 — Severity: suggestion — Status: open


Opportunity. The recorded gates do not cover the final code for the other daemon tests. Trigger (produced): fix pass 2 rewrote the ForwardAsync loop and the server's shutdown and request-read path, but `## Results` lists only daemon-01-server.cs and daemon-01b-server-build-identity.cs as rerun. daemon-03-served-app.cs, the only test that starts a real detached server through --daemon, and daemon-04-concurrency.cs, which covers cancellation and idle behavior, were last recorded before that rewrite. Impact: a regression in the real launch path or in cancellation would not show in the record. Fix: after the M6 change, rerun daemon-01, 01b, 02, 03, 04 and 05 and mcphost-01b, and record the results under the new fix pass. Recurrence: none beyond review; CI runs the full suite.

### M8 — Severity: nit — Status: open

- Location: source/timewarp-nuru-daemon/nuru-daemon-protocol.cs:24

Opportunity. Two small leftovers of the refusal reply. First, the protocol Design region lists every request and response field, but the error response is still shown as {"ok":false,"error":"..."}. It omits `notStarted` and does not say that the exact error text `stopping` now decides whether the client retries. That text is a bare literal in both the server session (line 159) and DecodeResult (line 175). Trigger (produced): someone rewords the server message, and the client silently stops retrying. Fix: document `notStarted` and `stopping` in the Design region and use one shared constant for the text. Second, Unavailable in nuru-daemon-client.cs:77 adds 'Error: the <app> server was shutting down. ' before messages that already start with 'Error:'. Trigger (produced): a --daemon retry whose new server fails to start prints 'Error: ... shutting down. Error: the <app> server exited with code ...'. Fix: drop the second 'Error:' when the prefix is added. Recurrence: the shared constant, plus an assertion on the retry failure text.

## Reviewer notes

I reviewed the fix commit 8e7b4a4c5 and the code it reaches: the server session's accept, drain and read paths, the client's ForwardAsync loop, the launcher, the protocol, the forwarding contract, the MCP invoker, the new tests, the served-apps page, the changelog and the record in work.md. M1 to M5 are fixed. The unlink, drain, close order holds under the server lock, connections are counted before reading, and a targeted check found no connected request without a reply. The remaining problem is on the client: a connect that fails just after a good ping is not retried, although the real server reaches that state about as often as it sends `stopping` (M6). The recorded test runs for the final code leave out the served-app and concurrency files (M7), and the wire format description and one error message need small corrections (M8). The restated goal matches the task card, so there is no misread.
