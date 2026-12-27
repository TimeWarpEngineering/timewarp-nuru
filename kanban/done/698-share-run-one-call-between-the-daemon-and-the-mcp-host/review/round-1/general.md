# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d714ed14b5e09f2f889809afc9ad12551cd89569..c5b6d6a269402e21b5791c599d9b224c71615aac
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:63

Violation. Moving the shared catch blocks replaced the justified `#pragma warning disable CA1031` plus `catch (Exception)` with `when (exception is not OutOfMemoryException)`, here and in RenderProblemOr at line 80. The rule being sidestepped is CA1031, and the filter also changes behaviour. The card did not ask for this, and Results mentions only removing obsolete suppression entries. Trigger (produced by a failure nobody chooses): a handler throws OutOfMemoryException, for example from an oversized array or string allocation. Before, both hosts returned a failure result with the message and any partial output. Now the exception leaves RunCallAsync. In the daemon, HandleAsync at nuru-daemon-server.session.cs:163 has the same filter, so the socket closes with no reply and the client reports LostAfterSending ('may have run the call but its result was lost'). In the MCP host the exception leaves CallAsync, so the invoker returns no tool result with the error text. Impact: this breaks the Design contract in nuru-daemon-server.cs ('a handler failure returns exit code 1 with the message on standard error') and the mcp-hosting.md statement that a handler exception returns isError with the error text. A renderer that throws OutOfMemoryException also hides the original error. Fix: restore the unfiltered `catch (Exception)` in both places, with the two original scoped CA1031 suppressions and their reasons, and move the baseline entry to this file. The count is lower than before because two copies became one. Recurrence: add a test in which a handler throws OutOfMemoryException and assert exit 1 with the message through the daemon, and isError with the message through the MCP host.

### M2 — Severity: suggestion — Status: open

- Location: documentation/user/features/mcp-hosting.md:210

Opportunity, documentation drift. The page presents 'structured content then comes from the rendered text: numbers and booleans are parsed back using the catalog return type' as something that happens only for a served app's forwarded call. After this change every call works that way. The change also alters results a user can see, and changelog.md has no entry for them: a forwarded string result now keeps an empty value and its own trailing newlines in structuredContent, and a local handler that writes output and then throws now lists the error before its standard output. Trigger: a reader using NuruMcpContentFormat.Json without a server, or anyone comparing results across versions. Impact: the documented local and forwarded difference no longer exists. Fix: move the rendered-text sentence to the structuredContent paragraph at line 225 and state it for all calls, then add one short Unreleased changelog entry citing 698. Recurrence: none needed beyond review; the shared mapper keeps the two paths the same.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru/io/nuru-console-router.cs:2

Opportunity. ConsoleRedirect was added to this file, but the Purpose region still describes only the router ('Sends Console.Out/Error writes made inside a call with CaptureConsole to that call's terminal'). The deleted files' reason for session-wide redirection was reduced to one line that does not say why a host redirects. Trigger: a reader looking for ConsoleRedirect, whose name matches neither the file name nor its Purpose. Impact: the region misstates the file's responsibility. Fix: extend Purpose to cover the session-wide redirect, and add to Design that a detached daemon points the writers at nothing while a stdio MCP host points standard output at standard error because stdout is the protocol stream. Moving the type to io/console-redirect.cs with its own regions is equally good. Recurrence: none; this is a judgment call on region text.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:97

Violation, constructed. A decimal result can become a wrong number in structuredContent under a comma-decimal culture. The generated renderer writes primitives with a culture-sensitive ToString() (handler-invoker-emitter.output.cs:96), and ParseRenderedScalar reads a decimal with NumberStyles.Number and the invariant culture, which accepts a comma as a thousands separator. Trigger (constructed): the host runs under a culture such as de-DE and a route returns 1.5m, so the text '1,5' parses as 15. A double in the same setup falls back to a string. The forwarded path already did this; the local path used the CLR value before this change. This comes from reading the code, not from running it. No org machine or command is known to run a host under such a culture, and this machine uses en_US. Impact: a wrong structured value in that setup only. Fix if it is ever needed: render numeric primitives with the invariant culture in the emitter and drop AllowThousands from the decimal parse. Recurrence: a de-DE case like routing-30 for structured content. Rationale for wontfix: constructed trigger, recorded once; it does not block.

## Reviewer notes

Reviewed the full product diff against the merge base, the previous versions of the MCP invoker and the daemon session, the forwarding contract, the generated render and return-type emitters, the MCP server, the changed tests, and the recorded Results.

The goal restatement matches the task, and all parts of RR-hosts-12 are present. The runner body is the daemon's former code with console capture, exclusivity and cancellation handling as constructor settings. The daemon still returns exit 130 on cancellation, and the MCP host still rethrows it.

Local MCP calls now bind inside the exclusive lease, as the daemon already did, and an exception from binding becomes a tool error. Both are acceptable. Error text now lists standard error before standard output on both paths, which work.md states.

ParseRenderedScalar gets catalog names such as int or System.Int32 and handles both. Nullable primitives are classed as json and take the JSON branch. A null result renders nothing and gives no structured content, while an empty string gives an empty value. The new test covers empty and newline-terminated strings.

The renamed test enums sit inside a namespace, so they do not collide with the other Env enums in the combined CI assembly. The other test edits are parameter and type renames and weaken no assertion.

The friend grants for the two hosts do not affect generator-75, which only checks that its consumer assembly name is not granted.

The problems found are the narrowed exception handling (M1), stale documentation and a missing changelog entry (M2), an incomplete Purpose region (M3), and a culture-dependent decimal parse recorded as constructed (M4).
