# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c5b6d6a269402e21b5791c599d9b224c71615aac..58766823a2fc0b09b0630540958496ca08b0bb5a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:57

Violation, now fixed. The OutOfMemoryException filters let a handler's allocation failure escape the runner. Both filters are gone, so the failure returns exit 1 with its message, and a renderer that runs out of memory falls back to the original message. mcphost-05-problem-errors.cs covers the local MCP path with a failing renderer and the daemon path through InvokeAsync, using InsufficientMemoryException, a subclass of OutOfMemoryException. The way CA1031 was satisfied in the replacement code is a separate finding, M5.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/mcp-hosting.md:225

Opportunity, documentation drift, now fixed. The rendered-text rule moved to the structuredContent paragraph and is stated for local and forwarded calls. The Unreleased section of changelog.md has an entry citing 698 for the preserved empty strings and trailing newlines and for the new error ordering. Both match the code in nuru-mcp-tool-invoker.cs.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/io/nuru-console-router.cs:2

Opportunity, now fixed. Purpose names both ConsoleRedirect and NuruConsoleRouter. Design says why the MCP host points stdout at stderr and why a detached daemon discards uncaptured writes. Both statements match the call sites at nuru-mcp-server.cs:53 and nuru-daemon-server.cs:133.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-mcphost/nuru-mcp-tool-invoker.cs:97

Violation, constructed. A decimal result can become a wrong number in structuredContent under a comma-decimal culture: the renderer writes primitives with a culture-sensitive ToString(), and ParseRenderedScalar reads decimals with NumberStyles.Number and the invariant culture, so '1,5' parses as 15. No org machine or command is known to run a host under such a culture. Fix if it is ever needed: render numeric primitives with the invariant culture and drop AllowThousands from the decimal parse. Rationale for wontfix: constructed trigger, recorded once; it does not block.

### M5 — Severity: bug — Status: open

- Location: source/timewarp-nuru/invocation/nuru-call-runner.cs:84

Violation. A dead guard silences CA1031. RenderProblemOr catches Exception and rethrows only `if (string.IsNullOrEmpty(fallback))`. That condition is never true: the exception caller passes $"Error: {exception.Message}", and every bind message I found in the generator emitters, NuruBindError.ForJsonMember and TryBind is a non-empty literal, nearly all starting with "Error:". The rethrow's only effect is to make the analyzer see a throw, and Results says so ('addressing CA1031 through explicit rethrow paths ... No suppressions added'). Trigger: any build; CA1031 no longer reports a catch-all that in practice always swallows. Impact: the deliberate catch-all has no recorded suppression or reason and is missing from the suppression baseline, and Design line 9 ('Without one, surface the renderer failure') documents a path that cannot run. Runtime behaviour is correct today. Fix: delete the guard and that Design sentence, and restore the scoped `#pragma warning disable CA1031` with its original reason ('A failing renderer must not hide the original error.'). In RunCallAsync, prefer the original two clauses: `catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)`, then `catch (Exception exception)` under a scoped CA1031 suppression with its original reason ('A handler failure is returned to the client as stderr and exit code 1.'). The rethrow there is real for MCP, but merging the clauses hides the daemon's catch-all from the rule too. Record CA1031: 2 for this file in .tools/timewarp/ganda/audit/suppression-baseline.json; the two host files held four before, so the total still drops. Recurrence: the suppression baseline audit tracks these once the suppressions are explicit.

### M6 — Severity: suggestion — Status: open

- Location: kanban/in-progress/698-share-run-one-call-between-the-daemon-and-the-mcp-host/work.md:44

Opportunity. The recorded validation does not cover the cancellation path the fix pass rewrote. The fix merged the OperationCanceledException clause into the general catch at nuru-call-runner.cs:57-66, but 'Round 1 fix validation' lists only the build, mcphost-05 and the audit. The runs of mcphost-03 (cancel only the cancelled call), daemon-01 (cancel on disconnect) and daemon-04 (cancel only the call whose client went away) were recorded before that edit. Trigger: a client cancels or disconnects during a call. Impact: exit 130 for the daemon and propagated cancellation for MCP have no recorded evidence after the last edit; by reading, the behaviour is unchanged. Fix: after the M5 edit, run mcphost-03-concurrency.cs, mcphost-05-problem-errors.cs, daemon-01-server.cs and daemon-04-concurrency.cs and record the results in work.md. Recurrence: none beyond rerunning the focused files that cover an edited path.

## Reviewer notes

Reviewed the fix delta ee9a95a2e..58766823a: the call runner's catch blocks, the console router regions, the MCP hosting page, the changelog, the new tests in mcphost-05 and the updated Results. Compared the catch blocks with the originals in both hosts at 39b938ac7, and traced every fallback message passed to RenderProblemOr. M1, M2 and M3 are resolved. M4 stays wontfix as a constructed trigger. Two new findings are open. M5: the replacement for the filter in RenderProblemOr is a rethrow behind an unreachable condition, which silences CA1031 without a suppression or a stated reason. M6: the cancellation catch was restructured, but the cancellation tests were not recorded as rerun afterwards. The goal restatement matches the task, so there is no misread. No build, test, audit or targeted command was run.
