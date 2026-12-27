## Goal (implementer restatement)

Read registrations correctly across files, namespaces and assemblies
- **RR-extract-01:** Constructed: a partial class can stop the generator, because nodes from another file are asked of the wrong semantic model.
- **RR-extract-02:** Constructed: an in-project AddX method cannot be lowered when its service type is in a namespace.
- **RR-extract-03:** Constructed: registering an instance is read as registering a type.
- **RR-extract-10:** Constructed: the decompiler uses a method number from one assembly to read another.
- Use one helper that returns the semantic model of a node's own file.
- Pass service types as symbols, not names. Add an "instance" kind of registration, reported like a factory.
- Match a method in the `lib/` assembly by type, name and parameters, not by its number in the reference assembly.

## Session

- 2026-12-27 Implement task 689 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:02:27Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1a627a04-8a8f-4f57-a9ed-794c0fee36aa, max-turns 200, artifacts verdict.json — 2026-12-27T09:06:40Z
- 2026-12-27 Fix pass for round 1 findings M1, M2 and M3. The original goal and checklist above still apply.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:11:23Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- Confirmed all four findings against the claimed tree. The type extraction helper now lives in service-extractor.type-resolution.cs.
- Roslyn declaration IDs select the implementation overload by containing type, name, generic arity and parameter signature. Body checks and caching use that module's token.
- Existing NURU054 cases caught inaccessible implementations during the symbol refactor. Bind the decompiled body with access checks deferred to the app compilation.
- The original test file exceeded the repository line limit with the new cases. Generator 82 runs separately in standalone CI.

## Results

The generator now binds partial declarations in their own files and keeps service and implementation symbols through AddX lowering. Source-generated DI reports supplied instances and factories as NURU053 and skips constructing them. When a package supplies reference and implementation DLLs, the decompiler resolves the matching overload in the implementation before reading its body.

### How to validate

- Smoke with `./bin/dev build` — passed with zero warnings and errors.
- Smoke with `./bin/dev test tests/timewarp-nuru-tests/generator/generator-42-extension-method-lowering-diagnostics.cs tests/timewarp-nuru-tests/generator/generator-82-registration-extraction.cs` in one call.
  - `generator-42-extension-method-lowering-diagnostics.cs` — 10 passed. Expect existing extension lowering and NURU052/NURU054 diagnostics to hold.
  - `generator-82-registration-extraction.cs` — 4 passed. Expect a cross-file route, namespaced construction, NURU053 for instances and a method group, and the wanted implementation despite a decoy overload.
  - `tests/ci-standalone/run-standalone-tests.cs` is a CI driver without a standalone Jaribu guard. CI runs it.
- `ganda repo audit --fix` — passed 47 checks, 0 failures, 3 warnings. The report noted a live task store read failure, unmatched paths and another active kitchen.

#### Round 1 fixes

- Smoke with `./bin/dev build` — passed with zero warnings and errors.
- Smoke with `./bin/dev test tests/timewarp-nuru-tests/generator/generator-{42,44,68,82}-*.cs` in one call.
  - `generator-42-extension-method-lowering-diagnostics.cs` — 10 passed. Expect extension lowering diagnostics to hold.
  - `generator-44-referenced-type-arguments.cs` — 2 passed. Expect referenced generic arguments to retain their qualified names.
  - `generator-68-add-logging-call-shapes.cs` — 8 passed. Expect supported logging calls to configure logging and unsupported delegates to warn.
  - `generator-82-registration-extraction.cs` — 4 passed. Expect all four task cases to hold.
- `generator-17-local-function-config.cs` has no standalone Jaribu guard. CI runs it.
- `ganda repo audit --fix` — initial skill line cap failure resolved by combining both runtime DI examples in one bullet. Rerun passed 47 checks with 0 failures and 3 warnings (task store, unmatched paths and another active kitchen).

### Review

- Round 1 (effort 3, roster `general`) reviewed 40eb7279e. No bugs. The four recommendations are implemented as the card asks, and the restatement matches the card.
- Round 1 opened M1 (suggestion), M2 (suggestion) and M3 (nit) for a fix pass. M4 (nit) is `wontfix`: constructed trigger, no observable failure.
- Round 2 (effort 2, roster `general`) reviewed the fix delta 40eb7279e..4b8b75575. M1, M2 and M3 are fixed. No new findings.
- Final counts: 0 open, 3 fixed (2 suggestions, 1 nit), 1 wontfix (nit).
- Disposition: `accepted-exceptions`, for M4 only. The rounds are under `review/round-1/` and `review/round-2/`.
- Fix pass addressed M1 by documenting supplied instances and updating the diagnostic title and extractor comments.
- M2 removed three unused ServiceDefinition helpers after confirming no callers in source or tests.
- M3 routed logging and HTTP client method groups through ForNode. Only the helper now calls `semanticModel.Compilation.GetSemanticModel` in the analyzer.
