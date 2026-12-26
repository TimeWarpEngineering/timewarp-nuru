# RR-hosts-08 by grok-4.7 (reviewer-grok)

RR-hosts-08 Revise
`serve --stop` during a slow call prints "server stopped" while that process can still hold `<socket>.lock`. That order is specified. `nuru-daemon-server.cs:41` says the listener is closed at once so a stop is visible while calls finish. `nuru-daemon-server.session.cs:44-46` cancels, closes the listener, then awaits the handlers. `StopAsync` (`nuru-daemon-client.cs:180-188`) returns true as soon as ping fails, and `nuru-daemon-server.cs:212-214` prints "server stopped." After the listener closes, ping fails while the handlers and the lock are still alive. `nuru-daemon-server.cs:37-38` already describes the next start: the lock holder may be finishing a call. `Should_stop_on_request_and_remove_the_socket` expects `StopAsync` to return true before the server task is awaited. Waiting for the lock would undo that design. The client sentence at `nuru-daemon-client.cs:21-22` (calls finish before the socket closes) is the stale one.

The unconditional `return true` is a separate hole. If ping is still a status when the 10 second deadline passes, the command still reports the server stopped. This server does not take that path on a slow call: the listener is already closed, so ping fails on the first probe.

Corrected claim: Violation. `NuruDaemonClient.StopAsync` returns true after a successful connect even when ping still answers at the 10 second deadline, and `serve --stop` prints "server stopped." A slow call is not that case. The listener closes first, ping fails, and the process may still be finishing the call and holding the lock, which the server Design specifies. Fix: when the deadline passes and ping still succeeds, return a still-answering result instead of success, and correct the client Design sentence. Leave the lock wait as it is.


Status: complete
