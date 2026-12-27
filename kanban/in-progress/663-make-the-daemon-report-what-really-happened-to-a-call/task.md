# Make the daemon report what really happened to a call

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-hosts-05:** A call that arrives as the server goes idle is cancelled or fails.
- [ ] **RR-hosts-07:** Constructed: one failed connection can stop the server or go unanswered.
- [ ] **RR-hosts-08:** Constructed: serve --stop says the server stopped when it still answers after 10 seconds.
- [ ] **RR-hosts-09:** A failed forward looks the same as a failed command.
- [ ] **RR-hosts-10:** The reason a background server failed to start is thrown away.

## What to do

- **Confirm first:** hosts-08. `StopAsync` returns true when the server still answers after its deadline.
- Return closed results: for a forwarded call (run here, completed, not started, lost after sending) and for a stop (not running,
  stopped, still answering).
- Count a connection from accept. Make "go idle" and "take a call" one step under a lock, and answer a late call with `stopping`.
- Keep serving after one failed connection or malformed request. Add the child's error output to the launch failure message.
- **Done when** a loop of calls around a short idle timeout never loses a call without saying so.

## Findings

### RR-hosts-05

- **Where:** `timewarp-nuru-daemon/nuru-daemon-server.session.cs:50-73`, `:90-95`, `:138-165`;
`timewarp-nuru-daemon/nuru-daemon-client.cs:85-93`
- **Fix:** count a connection from accept, and make "go idle" and "take a connection" one step under a lock. Answer a
  request that comes too late with a `stopping` reply, so that the client can start a new server or run the call itself.

### RR-hosts-07

- **Where:** `timewarp-nuru-daemon/nuru-daemon-server.session.cs:28-35`, `:104-112`;
`timewarp-nuru-daemon/nuru-daemon-protocol.cs:138-140`
- **Fix:** on a `SocketException` from accept, wait briefly and continue. Check the item kind in `DecodeRequest`.
  Answer any other exception with `EncodeError`.

### RR-hosts-08

- **Where:** `timewarp-nuru-daemon/nuru-daemon-client.cs:19-22`, `:165-189`;
`timewarp-nuru-daemon/nuru-daemon-server.session.cs:42-47`; `timewarp-nuru-daemon/nuru-daemon-server.cs:41`, `:212-214`
- **Fix:** return a "still answering" result, and correct the client Design sentence.

### RR-hosts-09

- **Where:** `timewarp-nuru-daemon/nuru-daemon-client.cs:53`, `:60`, `:70`, `:81`, `:92`;
`timewarp-nuru/invocation/nuru-route-forwarding.cs:71`
- **Fix:** return a closed result from the forwarder: run here, completed, not started (safe to retry), or lost after
  sending. RR-hosts-05 needs the third case too.

### RR-hosts-10

- **Where:** `timewarp-nuru-daemon/nuru-daemon-launcher.cs:61-69`, `:85-87`
- **Fix:** after `HasExited`, read stderr with a short time limit and add it to the message.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-hosts-08. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T11 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
