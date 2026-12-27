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

2026-12-28. Confirmed the two invoke paths, both console helpers and the separate MCP result mappers still exist. Task 663 landed the sealed result with NuruForwardOutcome.

The hosts share internal core types through friend assembly grants. ConsoleRedirect lives beside NuruConsoleRouter so process writer access stays in the existing console boundary. MCP uses the same stderr-first error ordering for both paths. Fixed TWA0023 naming diagnostics in four MCP test files to run the focused suites. The sample build needed Configuration=Release to locate the build task produced by dev build.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:23:10Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6f962570-4909-4719-8b97-9c4023482eb6, max-turns 120, artifacts verdict.json — 2026-12-27T18:26:22Z

## Results

The daemon and MCP host now use one core call runner for binding, invocation, rendering, exclusive access and problem handling. The daemon encodes its NuruForwardResult and MCP maps local and forwarded results identically. Structured scalars come from rendered output and the catalog type, keeping handler logs separate and preserving empty strings and trailing newlines. Both hosts share one console redirect.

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

## Review

- Round 1: Blocked — open M1, M2, M3
