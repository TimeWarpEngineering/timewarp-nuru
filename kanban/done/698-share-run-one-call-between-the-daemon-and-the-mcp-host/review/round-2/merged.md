# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c5b6d6a269402e21b5791c599d9b224c71615aac..58766823a2fc0b09b0630540958496ca08b0bb5a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:57

Violation, now fixed. The OutOfMemoryException filters let a handler's allocation failure escape the runner. Both filters are gone, so the failure returns exit 1 with its message, and a renderer that runs out of memory falls back to the original message. mcphost-05-problem-errors.cs covers the local MCP path with a failing renderer and the daemon path through InvokeAsync, using InsufficientMemoryException, a subclass of OutOfMemoryException. The way CA1031 was satisfied in the replacement code is a separate finding, M5.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/mcp-hosting.md:225

Opportunity, documentation drift, now fixed. The rendered-text rule moved to the structuredContent paragraph and is stated for local and forwarded calls. The Unreleased section of changelog.md has an entry citing 698 for the preserved empty strings and trailing newlines and for the new error ordering. Both match the code in nuru-mcp-tool-invoker.cs.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/io/nuru-console-router.cs:2

Opportunity, now fixed. Purpose names both ConsoleRedirect and NuruConsoleRouter. Design says why the MCP host points stdout at stderr and why a detached daemon discards uncaptured writes. Both statements match the call sites at nuru-mcp-server.cs:53 and nuru-daemon-server.cs:133.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:97

Violation, constructed. A decimal result can become a wrong number in structuredContent under a comma-decimal culture: the renderer writes primitives with a culture-sensitive ToString(), and ParseRenderedScalar reads decimals with NumberStyles.Number and the invariant culture, so '1,5' parses as 15. No org machine or command is known to run a host under such a culture. Fix if it is ever needed: render numeric primitives with the invariant culture and drop AllowThousands from the decimal parse. Rationale for wontfix: constructed trigger, recorded once; it does not block.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:84

Violation. A dead guard silences CA1031. RenderProblemOr catches Exception and rethrows only `if (string.IsNullOrEmpty(fallback))`. That condition is never true: the exception caller passes $"Error: {exception.Message}", and every bind message I found in the generator emitters, NuruBindError.ForJsonMember and TryBind is a non-empty literal, nearly all starting with "Error:". The rethrow's only effect is to make the analyzer see a throw, and Results says so ('addressing CA1031 through explicit rethrow paths ... No suppressions added'). Trigger: any build; CA1031 no longer reports a catch-all that in practice always swallows. Impact: the deliberate catch-all has no recorded suppression or reason and is missing from the suppression baseline, and Design line 9 ('Without one, surface the renderer failure') documents a path that cannot run. Runtime behaviour is correct today. Fix: delete the guard and that Design sentence, and restore the scoped `#pragma warning disable CA1031` with its original reason ('A failing renderer must not hide the original error.'). In RunCallAsync, prefer the original two clauses: `catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)`, then `catch (Exception exception)` under a scoped CA1031 suppression with its original reason ('A handler failure is returned to the client as stderr and exit code 1.'). The rethrow there is real for MCP, but merging the clauses hides the daemon's catch-all from the rule too. Record CA1031: 2 for this file in .tools/timewarp/ganda/audit/suppression-baseline.json; the two host files held four before, so the total still drops. Recurrence: the suppression baseline audit tracks these once the suppressions are explicit.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/698-share-run-one-call-between-the-daemon-and-the-mcp-host/work.md:44

Opportunity. The recorded validation does not cover the cancellation path the fix pass rewrote. The fix merged the OperationCanceledException clause into the general catch at nuru-call-runner.cs:57-66, but 'Round 1 fix validation' lists only the build, mcphost-05 and the audit. The runs of mcphost-03 (cancel only the cancelled call), daemon-01 (cancel on disconnect) and daemon-04 (cancel only the call whose client went away) were recorded before that edit. Trigger: a client cancels or disconnects during a call. Impact: exit 130 for the daemon and propagated cancellation for MCP have no recorded evidence after the last edit; by reading, the behaviour is unchanged. Fix: after the M5 edit, run mcphost-03-concurrency.cs, mcphost-05-problem-errors.cs, daemon-01-server.cs and daemon-04-concurrency.cs and record the results in work.md. Recurrence: none beyond rerunning the focused files that cover an edited path.

## Reviewer summary

Round 2 reviewed the fix delta ee9a95a2e..58766823a for task 698 on the general axis. The result is Blocked: M1, M2 and M3 are fixed, M4 stays wontfix, and there are two new open findings.

What the fix pass got right:
- A handler that throws an out-of-memory type now comes back as exit 1 with its message through the daemon, and as isError with its message through the MCP host. A test covers each.
- The MCP hosting page describes one structured-content rule for local and forwarded calls, and the changelog has an entry.
- The console router file now explains both types and why each host redirects.

Open findings:
- M5 (bug): the fix removed the exception filter but did not restore the scoped CA1031 suppression. RenderProblemOr instead has a rethrow behind a check that can never be true, because every fallback message starts with "Error:". Its only effect is to keep CA1031 quiet. Runtime behaviour is correct today.
- M6 (suggestion): the fix also rewrote the cancellation catch, but the recorded cancellation test runs predate that edit. Reading the code, the behaviour looks unchanged.

I ran no build, tests, audit or targeted command; this rests on reading the diff, the code and the recorded results. The implementer restatement still matches the task, so there is no misread to record. I did not edit work.md. The review disposition still has to go into its Results section once the findings close.

## Reviewer detail

fix pass needed for open findings M5, M6
