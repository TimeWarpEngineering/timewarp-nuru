# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2ac098f78c4aa666c3649d74e9e940aba21de56a..f5228c9c6d36523055aada45dca9874c5d0332e2
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-server.session.cs:61

Violation. A call that connects while the server goes idle is still dropped without a `stopping` reply, so RR-hosts-05 is only partly fixed. Trigger (produced): the idle timer sets IdleStopping and cancels the token, the pending AcceptAsync throws OperationCanceledException, the loop breaks, and listenerSocket.Close() discards every connection the kernel already queued. Those clients connected, and may have written their request, but were never accepted or counted. The `stopping` branch runs only when an accept happens to complete in that same instant. Impact: the client gets end-of-file or a reset and returns LostAfterSending with exit 1 and 'may have run the call', although the call never started. Auto mode then fails instead of running locally. Targeted check, run to confirm this suspected bug: `dotnet run idle-race.cs`, a throwaway program in /tmp using the real NuruDaemonServer with a 100 ms idle timeout, 60 shutdowns and 4 clients sending ping in a loop. Result: answered=15438, stoppingReply=6, connectedButNoReply=83. The loss happens before the request is read, so it applies equally to run and invoke. Fix: when stopping, first unlink the socket path (the session still runs under the server lock) so no new client can connect, then accept and answer every queued connection with `stopping` until none is left, then close the listener. Also reply `stopping` when an explicit stop cancels the read of an accepted connection whose request has not started; today that read is cancelled and the socket closes silently. Recurrence: the idle-edge test in M3.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-daemon/nuru-daemon-client.cs:96

Violation. A client with --daemon or autoStart that receives the `stopping` refusal fails the call with exit 1 and the text 'Error: stopping'. Trigger (produced): the ping succeeds, the server goes idle, and the run request is answered `stopping`; mayStart is true, so the NotStarted result is returned as is. Impact: the card says the reply exists 'so that the client can start a new server or run the call itself', and neither happens. It is also inconsistent within ForwardAsync: in Auto mode with AutoStart, a failed start (line 77) and a failed connect (line 89) both run locally, but this safe refusal fails. Fix: tell the `stopping` refusal apart from the different-build refusal, which should keep failing when mayStart is true. For example, send a closed reason on the wire instead of the notStarted boolean. On `stopping`, start a new server and resend once when mayStart is true. If that fails, Auto runs here and Require returns NotStarted with a message that names the app and says its server was shutting down. Recurrence: client tests for a `stopping` reply in Auto, Auto with AutoStart, and Require.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-daemon-tests/daemon-01b-server-build-identity.cs:114

Violation: missing required coverage. The card is done when 'a loop of calls around a short idle timeout never loses a call without saying so', and no test shows that. Should_finish_connections_that_span_the_idle_timeout sends five sequential calls that are each already accepted when the timeout passes, so no call ever arrives while the server is going idle. No test makes the real server send `stopping`; Should_distinguish_refusal_lost_reply_and_command_failure uses a fake listener with a hand-written reply. Trigger: M1 is present and all recorded tests pass. Impact: the main behavior of this change is unverified, and the Results claim that the server 'replies `stopping` when shutdown wins' has no evidence. Fix: add a test that runs several short-idle server lifetimes with concurrent clients connecting across the shutdown, and assert that every client that connected got either a result or `stopping`, never an empty reply. Record it in `## Results` and `### How to validate`. Recurrence: that test.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/served-apps.md:57

Opportunity: documentation and Design drift. The page says 'A call is never retried locally after its request reached the server, because the handler may already have run.' The Design region in source/timewarp-nuru-daemon/nuru-daemon-client.cs:13-15 says the same ('once the request is sent the call is never retried locally'). ForwardAsync now does run locally in Auto mode after a notStarted refusal. Trigger (produced): any Auto call that is answered `stopping`. Impact: a reader gets the wrong retry rule, and the Design region, which is an intent source, contradicts the code below it. The page also does not say that `serve --stop` now exits 1 when the server is still answering after 10 seconds. Fix: state the real rule in both places: a call the server refused before starting is safe to run again, and a call whose reply was lost is never retried. Add the `serve --stop` exit code. Match the final M2 behavior. Recurrence: none beyond review; this is prose that only judgment can keep right.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:8

Opportunity. The Unreleased section has no entry for this change, although it breaks public API and changes behavior, and that section records such changes with their task ids. Trigger (produced): a repository with its own INuruRouteForwarder, or one that calls NuruDaemonClient.StopAsync, upgrades and stops compiling with no note to explain it. Impact: `work.md` holds the only migration advice, and package consumers do not see it. Fix: add entries tagged (663) for ForwardAsync returning a non-null NuruForwardResult with NuruForwardOutcome (return NuruForwardResult.RunHere() where null was returned), StopAsync returning NuruDaemonStopResult instead of bool, `serve --stop` exiting 1 when the server still answers, and launch failures including the server's stderr. Recurrence: a proposed audit check that a public API change comes with a changelog entry.

## Reviewer summary

I reviewed the daemon change at f5228c9c6 against the task card. RR-hosts-05 is only partly fixed, so this round needs a fix pass for five open findings: three bugs and two suggestions.

RR-hosts-07, 08, 09 and 10 are fixed as the card asks. The server keeps running after accept errors and malformed requests. Forwarding and stop return closed results. A failed launch now includes the child's stderr.

What is still wrong:
- M1: calls that connect while the server goes idle can still be dropped without a `stopping` reply. In a check of 60 idle shutdowns with 4 clients, 83 connected requests got no reply and only 6 got `stopping`.
- M2: a client using `--daemon` or autoStart that does get `stopping` exits 1 with `Error: stopping`. It neither starts a new server nor runs the call itself.
- M3: no test makes the real server send `stopping`, and the card's "Done when" loop is not tested at the idle edge.
- M4 and M5: the documentation, a Design comment and the changelog do not match the new behavior.

I ran one targeted check, a throwaway program in /tmp that used the real `NuruDaemonServer`, to confirm M1. It needed a second launch because the first failed to compile on an analyzer rule. I deleted it afterwards. I did not run the build, test suite, audit or hooks; I relied on the record in `work.md`. The implementer's restated goal matches the task, so there is no misread to record. I changed no files in the worktree.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
