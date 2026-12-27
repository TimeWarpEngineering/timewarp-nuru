# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2ac098f78c4aa666c3649d74e9e940aba21de56a..f5228c9c6d36523055aada45dca9874c5d0332e2
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:61

Violation. A call that connects while the server goes idle is still dropped without a `stopping` reply, so RR-hosts-05 is only partly fixed. Trigger (produced): the idle timer sets IdleStopping and cancels the token, the pending AcceptAsync throws OperationCanceledException, the loop breaks, and listenerSocket.Close() discards every connection the kernel already queued. Those clients connected, and may have written their request, but were never accepted or counted. The `stopping` branch runs only when an accept happens to complete in that same instant. Impact: the client gets end-of-file or a reset and returns LostAfterSending with exit 1 and 'may have run the call', although the call never started. Auto mode then fails instead of running locally. Targeted check, run to confirm this suspected bug: `dotnet run idle-race.cs`, a throwaway program in /tmp using the real NuruDaemonServer with a 100 ms idle timeout, 60 shutdowns and 4 clients sending ping in a loop. Result: answered=15438, stoppingReply=6, connectedButNoReply=83. The loss happens before the request is read, so it applies equally to run and invoke. Fix: when stopping, first unlink the socket path (the session still runs under the server lock) so no new client can connect, then accept and answer every queued connection with `stopping` until none is left, then close the listener. Also reply `stopping` when an explicit stop cancels the read of an accepted connection whose request has not started; today that read is cancelled and the socket closes silently. Recurrence: the idle-edge test in M3.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:96

Violation. A client with --daemon or autoStart that receives the `stopping` refusal fails the call with exit 1 and the text 'Error: stopping'. Trigger (produced): the ping succeeds, the server goes idle, and the run request is answered `stopping`; mayStart is true, so the NotStarted result is returned as is. Impact: the card says the reply exists 'so that the client can start a new server or run the call itself', and neither happens. It is also inconsistent within ForwardAsync: in Auto mode with AutoStart, a failed start (line 77) and a failed connect (line 89) both run locally, but this safe refusal fails. Fix: tell the `stopping` refusal apart from the different-build refusal, which should keep failing when mayStart is true. For example, send a closed reason on the wire instead of the notStarted boolean. On `stopping`, start a new server and resend once when mayStart is true. If that fails, Auto runs here and Require returns NotStarted with a message that names the app and says its server was shutting down. Recurrence: client tests for a `stopping` reply in Auto, Auto with AutoStart, and Require.

### M3 — Severity: bug — Status: open

- Location: tests/timewarp-nuru-daemon-tests/daemon-01b-server-build-identity.cs:114

Violation: missing required coverage. The card is done when 'a loop of calls around a short idle timeout never loses a call without saying so', and no test shows that. Should_finish_connections_that_span_the_idle_timeout sends five sequential calls that are each already accepted when the timeout passes, so no call ever arrives while the server is going idle. No test makes the real server send `stopping`; Should_distinguish_refusal_lost_reply_and_command_failure uses a fake listener with a hand-written reply. Trigger: M1 is present and all recorded tests pass. Impact: the main behavior of this change is unverified, and the Results claim that the server 'replies `stopping` when shutdown wins' has no evidence. Fix: add a test that runs several short-idle server lifetimes with concurrent clients connecting across the shutdown, and assert that every client that connected got either a result or `stopping`, never an empty reply. Record it in `## Results` and `### How to validate`. Recurrence: that test.

### M4 — Severity: suggestion — Status: open

- Location: documentation/user/features/served-apps.md:57

Opportunity: documentation and Design drift. The page says 'A call is never retried locally after its request reached the server, because the handler may already have run.' The Design region in source/timewarp-nuru-daemon/nuru-daemon-client.cs:13-15 says the same ('once the request is sent the call is never retried locally'). ForwardAsync now does run locally in Auto mode after a notStarted refusal. Trigger (produced): any Auto call that is answered `stopping`. Impact: a reader gets the wrong retry rule, and the Design region, which is an intent source, contradicts the code below it. The page also does not say that `serve --stop` now exits 1 when the server is still answering after 10 seconds. Fix: state the real rule in both places: a call the server refused before starting is safe to run again, and a call whose reply was lost is never retried. Add the `serve --stop` exit code. Match the final M2 behavior. Recurrence: none beyond review; this is prose that only judgment can keep right.

### M5 — Severity: suggestion — Status: open

- Location: changelog.md:8

Opportunity. The Unreleased section has no entry for this change, although it breaks public API and changes behavior, and that section records such changes with their task ids. Trigger (produced): a repository with its own INuruRouteForwarder, or one that calls NuruDaemonClient.StopAsync, upgrades and stops compiling with no note to explain it. Impact: `work.md` holds the only migration advice, and package consumers do not see it. Fix: add entries tagged (663) for ForwardAsync returning a non-null NuruForwardResult with NuruForwardOutcome (return NuruForwardResult.RunHere() where null was returned), StopAsync returning NuruDaemonStopResult instead of bool, `serve --stop` exiting 1 when the server still answers, and launch failures including the server's stderr. Recurrence: a proposed audit check that a public API change comes with a changelog entry.

## Reviewer notes

I reviewed the full diff from origin/master, the complete session, server, client and launcher files, the protocol changes, the forwarding contract in core, the MCP invoker, the generator's calls into forwarding and stop, the changed tests, the served-apps page, the changelog and the kitchen record.

RR-hosts-05 is partly fixed. Counting a connection from accept, and deciding to go idle under the same lock, correctly protects accepted connections. Connections still queued in the kernel when the listener closes are dropped without a reply (M1, confirmed by one targeted check). A client that may start a server does not recover from the `stopping` reply (M2). The tests do not reach either case (M3).

RR-hosts-07 is fixed: accept errors are retried after 50 ms, request item kinds are checked, and other exceptions are answered with an error. RR-hosts-08 is fixed: the ten-second deadline now returns StillAnswering, the CLI exits 1, and the client Design sentence about the listener was corrected. The implementer recorded confirming it before the edit, as the card required. RR-hosts-09 is fixed: the forwarder returns a closed outcome, and both consumers (generated CLI forwarding and the MCP invoker) handle RunHere and pass the other outcomes through. RR-hosts-10 is fixed: stderr is read with a 500 ms limit after the child exits and added to the message.

The breaking API changes are intentional, and I found no caller in this repository left broken. The lambda renames in the tests answer a naming analyzer and weaken no assertion. The remaining gaps are the outdated retry rule in the documentation and Design region (M4) and the missing changelog entries (M5).

The recorded Results list a build and seven targeted test files. I did not rerun them. The restated goal matches the task.
