# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d714ed14b5e09f2f889809afc9ad12551cd89569..c5b6d6a269402e21b5791c599d9b224c71615aac
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:63

Violation. Moving the shared catch blocks replaced the justified `#pragma warning disable CA1031` plus `catch (Exception)` with `when (exception is not OutOfMemoryException)`, here and in RenderProblemOr at line 80. The rule being sidestepped is CA1031, and the filter also changes behaviour. The card did not ask for this, and Results mentions only removing obsolete suppression entries. Trigger (produced by a failure nobody chooses): a handler throws OutOfMemoryException, for example from an oversized array or string allocation. Before, both hosts returned a failure result with the message and any partial output. Now the exception leaves RunCallAsync. In the daemon, HandleAsync at nuru-daemon-server.session.cs:163 has the same filter, so the socket closes with no reply and the client reports LostAfterSending ('may have run the call but its result was lost'). In the MCP host the exception leaves CallAsync, so the invoker returns no tool result with the error text. Impact: this breaks the Design contract in nuru-daemon-server.cs ('a handler failure returns exit code 1 with the message on standard error') and the mcp-hosting.md statement that a handler exception returns isError with the error text. A renderer that throws OutOfMemoryException also hides the original error. Fix: restore the unfiltered `catch (Exception)` in both places, with the two original scoped CA1031 suppressions and their reasons, and move the baseline entry to this file. The count is lower than before because two copies became one. Recurrence: add a test in which a handler throws OutOfMemoryException and assert exit 1 with the message through the daemon, and isError with the message through the MCP host.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/mcp-hosting.md:210

Opportunity, documentation drift. The page presents 'structured content then comes from the rendered text: numbers and booleans are parsed back using the catalog return type' as something that happens only for a served app's forwarded call. After this change every call works that way. The change also alters results a user can see, and changelog.md has no entry for them: a forwarded string result now keeps an empty value and its own trailing newlines in structuredContent, and a local handler that writes output and then throws now lists the error before its standard output. Trigger: a reader using NuruMcpContentFormat.Json without a server, or anyone comparing results across versions. Impact: the documented local and forwarded difference no longer exists. Fix: move the rendered-text sentence to the structuredContent paragraph at line 225 and state it for all calls, then add one short Unreleased changelog entry citing 698. Recurrence: none needed beyond review; the shared mapper keeps the two paths the same.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/io/nuru-console-router.cs:2

Opportunity. ConsoleRedirect was added to this file, but the Purpose region still describes only the router ('Sends Console.Out/Error writes made inside a call with CaptureConsole to that call's terminal'). The deleted files' reason for session-wide redirection was reduced to one line that does not say why a host redirects. Trigger: a reader looking for ConsoleRedirect, whose name matches neither the file name nor its Purpose. Impact: the region misstates the file's responsibility. Fix: extend Purpose to cover the session-wide redirect, and add to Design that a detached daemon points the writers at nothing while a stdio MCP host points standard output at standard error because stdout is the protocol stream. Moving the type to io/console-redirect.cs with its own regions is equally good. Recurrence: none; this is a judgment call on region text.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:97

Violation, constructed. A decimal result can become a wrong number in structuredContent under a comma-decimal culture. The generated renderer writes primitives with a culture-sensitive ToString() (handler-invoker-emitter.output.cs:96), and ParseRenderedScalar reads a decimal with NumberStyles.Number and the invariant culture, which accepts a comma as a thousands separator. Trigger (constructed): the host runs under a culture such as de-DE and a route returns 1.5m, so the text '1,5' parses as 15. A double in the same setup falls back to a string. The forwarded path already did this; the local path used the CLR value before this change. This comes from reading the code, not from running it. No org machine or command is known to run a host under such a culture, and this machine uses en_US. Impact: a wrong structured value in that setup only. Fix if it is ever needed: render numeric primitives with the invariant culture in the emitter and drop AllowThousands from the decimal parse. Recurrence: a de-DE case like routing-30 for structured content. Rationale for wontfix: constructed trigger, recorded once; it does not block.

## Reviewer summary

Round 1 reviewed commit c5b6d6a26 (task 698) at effort 2 on the general axis. The result is Blocked: three findings are open and one is recorded as wontfix.

The change does what the card asks:
- One internal NuruCallRunner in core binds, invokes, renders, takes the exclusive lease and maps errors.
- The daemon encodes its NuruForwardResult, and the MCP host maps local and forwarded results through one ToToolResult.
- WriteScalar's CLR switch is gone, and one ConsoleRedirect lives in core.
- The implementer restatement matches the task, so there is no misread to record.

Open findings:
- M1 (bug): the two catch-all handlers lost their CA1031 suppressions and gained an OutOfMemoryException filter. A handler failure that used to come back as exit 1 with its message now escapes the runner.
- M2 (suggestion): the MCP hosting page and the changelog do not reflect the new local behaviour.
- M3 (nit): the Purpose region of nuru-console-router.cs does not cover the ConsoleRedirect type that moved into it.

M4 (nit, wontfix) is a decimal parsing problem that appears only under a comma-decimal culture, which no org machine is known to use.

I ran no build, tests or audit, and no targeted command. I read the recorded results instead. They cover the runner, both hosts, forwarding, cancellation and concurrency. They do not list daemon-01b, daemon-02, daemon-05, mcphost-02, mcphost-04, mcphost-07, mcphost-08 or generator-75, so those rest on CI.

One risk to know about: the Daemon and McpHost packages now call internal core types through friend access. The three packages must therefore be upgraded together.

I did not edit work.md. The review disposition still has to go into its Results section after the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
