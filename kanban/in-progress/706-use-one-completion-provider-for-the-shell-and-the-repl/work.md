## Session

2026-12-27 · Task 706 in the claimed worktree, following 659.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:44:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6dc7bc27-3a13-4855-8976-5a229645f83c, max-turns 120, artifacts verdict.json — 2026-12-27T12:46:28Z

## Goal (implementer restatement)

- Use one completion provider for the shell and the REPL.
- RR-repl-14: Shell and REPL completion are two systems, and only one sees registered sources.
- One provider and one handler for both.
- The REPL then also sees registered completion sources.
- Delete the second emitted method.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6

## Notes

The sample registers env and tag sources before AddRepl. The reviewed split was still present after 659. ReplEmitter generated a second provider and TabCompletionHandler bypassed DynamicCompletionHandler. The scaffold already emits the shell provider for REPL-only apps. Direct RunReplAsync also needs the app's idempotent registry setup.

The public IReplRouteProvider contract was removed. Direct callers of ReplSession.RunAsync and custom REPL providers must use IShellCompletionProvider. Its word array includes the executable, and its cursor is a word index. Syntax highlighting uses the same provider's command prefixes.

## Results

Shell completion and REPL Tab now share one generated provider and DynamicCompletionHandler's lookup by parameter name, then type, then generated candidates. The REPL uses the app's registered sources for both interactive startup and direct RunReplAsync. Syntax highlighting reuses the shared command prefixes. The duplicate provider and its emitted completion method are gone.

### How to validate

- Smoke — Run the completion sample with --interactive and press Tab after `deploy `. Compare the choices with `__complete 2 app deploy`.
- Expect — Both show the registered environment names. Only shell output includes a directive. The endpoint and parameter tests also check the same app through both paths, including a partial argument on direct REPL entry.
- `./bin/dev build` passed after resolving TWA0053 and TWA0023.
- The serial test run passed after correcting IDE2000 in repl-08 and repl-14 and existing TWA0023 and RCS1021 diagnostics in completion-28. Only those three files were rerun.
- `./bin/dev test tests/timewarp-nuru-tests/completion/completion-27-endpoint-protocol.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-33-yank-arguments.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-39-no-duplicate-options.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-40-reader-state-desync.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-43-wrapped-line-redraw.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-46-key-binding-config-loader.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-50-linux-shortcuts.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-16-enum-completion.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-08-syntax-highlighting.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-14-performance.cs` passed.
- `./bin/dev test tests/timewarp-nuru-tests/completion/completion-28-parameter-info.cs` passed.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task store and 101 unmatched written paths.
