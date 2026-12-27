## Goal (implementer restatement)

- Share "run one call" between the daemon and the MCP host (RR-hosts-12).
- Use the closed result of task 663.
- One method in TimeWarp.Nuru takes the app, route, JSON arguments and options and returns a NuruForwardResult.
- The daemon encodes it, and the MCP host maps it once for both paths.
- ParseRenderedScalar serves both, and WriteScalar's CLR switch can go.
- Move the one ConsoleRedirect to core.
- Check each place against snapshot 1bd08a7dd before changing it.
- Change only what this card names. Stop before a release.

## Session

2026-12-28. Round 2 M5 and M6. Remove the unreachable fallback guard and verify cancellation and failure handling in both hosts.

2026-12-28. Fix pass for M1–M3. Preserve handler failures and renderer fallback across both hosts, document shared MCP behavior and explain session redirection.

2026-12-28. Confirmed the two invoke paths, both console helpers and the separate MCP result mappers still exist. Task 663 landed the sealed result with NuruForwardOutcome.

The hosts share internal core types through friend assembly grants. ConsoleRedirect lives beside NuruConsoleRouter so process writer access stays in the existing console boundary. MCP uses the same stderr-first error ordering for both paths. Fixed TWA0023 naming diagnostics in four MCP test files to run the focused suites. The sample build needed Configuration=Release to locate the build task produced by dev build.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:23:10Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6f962570-4909-4719-8b97-9c4023482eb6, max-turns 120, artifacts verdict.json — 2026-12-27T18:26:22Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T18:32:42Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T18:38:49Z

## Results

The daemon and MCP host now use one core call runner for binding, invocation, rendering, exclusive access and problem handling. The daemon encodes its NuruForwardResult and MCP maps local and forwarded results identically. Structured scalars come from rendered output and the catalog type, keeping handler logs separate and preserving empty strings and trailing newlines. Both hosts share one console redirect.

Round 1 addressed M1–M3. Both hosts return allocation failures through their normal error paths. The runner rethrows requested MCP cancellation and keeps the original diagnostic if rendering fails. The MCP page and changelog describe the shared mapping and visible changes. The console file explains why the hosts redirect session output. M4 remains deferred per review for comma-decimal cultures.

Round 2 addressed M5 and M6. The runner observes handler faults through the task as the CLI does, catches cancellation separately and runs the problem renderer in the call context. A failed or cancelled renderer preserves the original diagnostic. This removes the dead guard and both general catches without adding the proposed CA1031 suppressions, which the task did not authorize.

### Review disposition

Accepted exceptions after 3 rounds at effort 2 on the general axis, with 0 open findings.

- Fixed: M1 and M5 (bugs), M2 and M6 (suggestions), M3 (nit).
- Wontfix: M4 (nit). A decimal result can become a wrong number in structured content under a comma-decimal culture. This is a constructed trigger, because no org machine or command is known to run a host under such a culture.
- Trail: `review/review-framework.md` and `review/round-1/` through `review/round-3/`.

### How to validate

Smoke the served app with CLI and MCP calls, then exercise local MCP JSON tools, failed bindings, concurrent handlers and cancellation with the focused files below. Expect one server PID, typed results without console logs, isolated output and cancellation, and matching rendered errors.

- `./bin/dev build` passed after fixing comment placement and scalar line-ending diagnostics.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01-tools.cs` passed 7, including empty and multiline strings.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` passed 12.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-03-concurrency.cs` passed 6.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-05-problem-errors.cs` passed 5.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-06-json-member-bind-errors.cs` passed 5.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-01-server.cs` passed 12.
- `Configuration=Release ./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-03-served-app.cs` passed 1 after the default Debug sample build failed with MSB4062.
- `./bin/dev test tests/timewarp-nuru-daemon-tests/daemon-04-concurrency.cs` passed 6.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. Removed obsolete suppression entries.

### Round 1 fix validation

Smoke a simulated allocation failure through the daemon and local MCP with a failing problem renderer. Expect daemon exit 1 with the message, a subsequent successful call, and MCP isError with the original message.

- `./bin/dev build` passed after addressing CA1031 through explicit rethrow paths and moving a comment to Design for TWA0053. No suppressions added.
- `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-05-problem-errors.cs` passed 6 tests. CA2201 reserves OutOfMemoryException for the runtime, so the fixture throws its subclass InsufficientMemoryException.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings.

### Round 2 fix validation

Smoke cancellation during concurrent calls, daemon disconnects and a failing renderer. Expect MCP cancellation to propagate, daemon cancellation to return 130, unrelated calls to complete and the original error to survive renderer failure.

- `./bin/dev build` passed.
- Ran the following files together in one sequential `./bin/dev test` invocation.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-03-concurrency.cs` passed 6.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-05-problem-errors.cs` passed 6.
  - `tests/timewarp-nuru-daemon-tests/daemon-01-server.cs` passed 12.
  - `tests/timewarp-nuru-daemon-tests/daemon-04-concurrency.cs` passed 6.
- `ganda repo audit --fix` passed 48 checks with 0 failures. Warnings covered one unreadable live task and 32 unmatched written paths.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M5, M6
- Round 3: Done
