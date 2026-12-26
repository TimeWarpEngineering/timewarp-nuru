## Goal (implementer restatement)

- Make the release verify step refuse a Debug DLL
- TimeWarpEngineering/timewarp-amuru#174
- In the verify step of `TimeWarp.Nuru.DevCli`, open every packed DLL, analyzers included, and refuse one that was built in Debug. Name the package and the DLL in the error.
- Test with a Release package and a Debug one.
- List our repositories whose current packages would be refused in `work.md`.
- A repository that takes this check needs Release packages first, or its next release is refused.

## Session

2026-12-26 — Amuru 174 is done. Checked review 173 decisions, T33, disposition and RR-build-01 against the current single-assembly gate.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T05:39:56Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e0586c87-cf6e-451c-a914-63dd1a6d9fb4, max-turns 80, artifacts verdict.json — 2026-12-26T05:42:11Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T05:43:53Z

## Repositories whose packages would be refused

On 2026-12-26 I ran the shared check on 79 package IDs, using the latest versions in the NuGet.org flat-container indexes for cached TimeWarp.*, TimeWarp-* and Roslynk IDs plus published IDs found in local source projects. This covers available public packages. Private feeds and unpublished projects were outside the survey. Each DLL below reported Debug and flags 0x107.

- timewarp-amuru — TimeWarp.Amuru 3.0.0-beta.18 contains timewarp-amuru.dll and analyzers/dotnet/cs/timewarp-amuru-analyzers.dll. TimeWarp.Amuru.Tools at the same version contains timewarp-amuru-tools.dll. Both locally built beta.19 packages pass after task 174.
- timewarp-builder — TimeWarp.Builder 2.1.0-beta.3 contains TimeWarp.Builder.dll.
- timewarp-nuru — TimeWarp.Nuru.Search 4.0.0-beta.31 bundles TimeWarp.Builder.dll and timewarp-amuru.dll. The local Release build reproduced both failures. Upgrade both dependencies to published Release builds before the next release. The older TimeWarp.Nuru.Mcp 3.0.0-beta.76 also contains TimeWarp.Nuru.Mcp.dll, TimeWarp.Nuru.dll and timewarp-amuru.dll. MCP packing is now opt-in.
- timewarp-ganda — TimeWarp.Skills 1.0.0-beta.23 bundles TimeWarp.Nuru.dll, timewarp-amuru-tools.dll and timewarp-amuru.dll.

Optimized dependencies can omit AssemblyConfiguration, including Microsoft's logging abstractions. Native SQLite and graphics DLLs have no CLR metadata. The scan opens those entries and applies the Debug checks to managed assemblies. The existing stricter Release requirement for Nuru's main assembly stays in place.

## Results

Release verification now inspects every DLL in the downloaded packages before push. The shared DevCli check reports the package and entry path for each managed DLL marked Debug or built with optimizations disabled, including analyzers and bundled dependencies. Nuru.Search currently fails this check until its Builder and Amuru dependencies ship optimized builds and Nuru takes them.

### How to validate

- Smoke — run the focused package tests below and inspect the reported failures from the shared check against the packages listed above.
- Expect — optimized Release packages pass. A Debug DLL in a later package, including an analyzer, stops promotion and identifies both the package and the DLL. Native dependencies do not trigger the managed check.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs` passed all five tests after correcting TWA0023 names in the fixture.
- `ganda repo audit --fix` passed with 44 checks, zero failures and two warnings. The audit advanced the package version to 4.0.0-beta.32.

### Documentation fix pass

- M1 — Step 5/6 now explains the DLL refusal and how to recover after tagging.
- M2 — Added the DevCli migration steps, native DLL null handling and an Unreleased changelog entry.
- Smoke — compare the guide and migration notes with the release endpoint and shared helper.
- Expect — the abort text matches and custom pipelines know when to call the check and stop promotion.
- No test files changed or were named in either finding. The build and focused test results above still apply.
- `ganda repo audit --fix` passed 44 checks with zero failures and two warnings. `git diff --check` passed.

### Review disposition

- Round 1 (effort 1, general, commit de21df3bc): 0 bugs, 2 open suggestions, both documentation. M1 is the release guide's Step 5/6. M2 is the changelog and the DevCli migration notes. A fix pass was requested. The code has no findings.
- One targeted check: a read-only scan of cached and local packages for the 0x107 Debuggable value. It agrees with the list above for TimeWarp.Amuru beta.18 and beta.19, TimeWarp.Builder beta.3 and TimeWarp.Nuru.Search beta.31. The other TimeWarp.Nuru packages in `artifacts/packages` are clean.
- Round 2 (effort 1, general, commit e5a21ed7b): M1 and M2 are fixed, and there are no new findings. The review compared the new text with the release endpoint and the shared helper.
- Final counts: bug 0; suggestion 0 open, 2 fixed, 0 wontfix; nit 0. Disposition: `clean`.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
