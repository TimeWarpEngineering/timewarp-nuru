## Session

Task 709 implementer, 2026-12-27, claimed task worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:54:50Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:57:12Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6767b0b3-c7e3-4517-aca0-e82c985ad87d, max-turns 80, artifacts verdict.json — 2026-12-27T15:59:29Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T16:03:51Z

## Goal (implementer restatement)

- Ship the JSON task without the DLLs it does not need.
- RR-package-08: The JSON task ships 12 MB it does not need, and runs slower because of it.
- Confirm first: build one consumer app against a package without the six support files, and compare the generated JSON context. Stop here if it differs.
- Then try loading Roslyn from the SDK, and time several builds. The gain of 0.4 s was measured once. The size, 12.2 MB, was measured twice.
- Check that each place still looks as described before changing it. If the finding does not hold in the current code, drop that part and say so here.
- Stop packing the first six. Load Roslyn from the SDK folder. Test Visual Studio's MSBuild before relying on this, if anyone uses it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Both the pack list and the layout check still required all eight DLLs. The SDK Roslyn ceiling remains in .editorconfig. Before editing product code, I restored a net11.0 consumer from isolated feeds for 4.0.0-beta.31 with and without the six support DLLs listed in review 643. Both generated the same context for a query returning an Item record. The shared fallback excluded TimeWarp.Nuru.

## Results

The JSON task now loads Roslyn from the SDK selected by MSBuild. The package and layout check retain the task, analyzer and decompiler under build/net11.0. Removing eight DLLs saves 12,247,912 uncompressed bytes. In three local rebuilds per configuration, median task time fell from 1,120 ms to 502 ms with byte-identical generated contexts.

Review disposition: clean after 2 rounds at effort 1 (roster: general). One nit was raised (M1, a stale comment in Directory.Packages.props) and fixed. No findings are open or wontfix. See `review/review-framework.md` and `review/round-2/merged.md`.

### How to validate

- Smoke — Restore a net11.0 app with a query returning `new Item(42)` from the local package in a separate NuGet cache. Run `dotnet msbuild smoke.csproj -t:Rebuild -nr:false -clp:PerformanceSummary` three times. Compare `obj/Debug/net11.0/NuruUserTypesJsonContext.g.cs` with a control package containing the original DLLs and omitting the RoslynDirectory task argument.
- Expect — Only TimeWarp.Nuru.Build.dll, TimeWarp.Nuru.Analyzers.dll and ICSharpCode.Decompiler.dll remain in build/net11.0. The generated context registers Item and matches the control byte for byte.
- Linux SDK 11.0.101, local beta.32 package. Control task times were 1168, 1120 and 1114 ms. Removing six support DLLs alone gave 1317 ms in one run. SDK Roslyn gave 502, 697 and 399 ms. All seven outputs matched the initial beta.31 context (SHA-256 `8548084adcdfad9feebcdbe2d75d3bbed36a2a691b02857acf466c3a9d6c9cf4`). Visual Studio MSBuild was unavailable on Linux and no workflow invoking it was found.
- `./bin/dev build` passed after fixing comment placement and explicit type and naming diagnostics.
- `./bin/dev test` ran the following four files in one invocation.
- `tests/timewarp-nuru-tests/generator/generator-60-json-context-referenced-endpoints.cs` passed 7/7.
- `tests/timewarp-nuru-tests/devcli/nupkg-layout-01-check.cs` passed 4/4.
- `tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs` passed 3/3.
- `tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs` passed 5/5.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings covering other task state, a task store read and unmatched paths.
- Verify fix pass — `ganda kanban reconcile --task-id 709` landed the checklist and work log. `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. No tests changed or were named in the finding.
- Review fix M1 — Corrected the comment on Microsoft.Build.Utilities.Core in Directory.Packages.props. The consumer's SDK supplies the MSBuild assemblies at runtime. No package versions or build settings changed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs` passed 3/3 on the comment fix.
- Review fix M1 — `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings about other task state, a task store read and unmatched paths.
