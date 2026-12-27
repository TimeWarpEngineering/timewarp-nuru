## Goal (implementer restatement)

- Check attribute and fluent routes with one set of rules
- **RR-parsing-04:** Constructed: an optional value before a required segment passes validation and then crashes.
- **RR-parsing-05:** Constructed: attribute endpoints skip the pattern rules that fluent routes must pass.
- **RR-parsing-06:** Constructed: two names that become the same C# member are not reported.
- **RR-extract-11:** Route segments and property bindings come from two parallel walks.
- Extract each segment and its binding in one walk, as one record.
- Run the pattern rules on the route model, where both styles meet, and delete `SemanticValidator`.
- Report a required segment after an optional value, and two names that become the same C# member.
- **Fix:** do not reset the state. Report NURU_S006 when any required positional or literal follows an optional one, and
  NURU_S002 for a second optional.

- **Fix:** run the rules on `RouteDefinition` segments in `ModelValidator`, where both styles meet. Delete
  `SemanticValidator`, the second copy of NURU_S011, and the mapping from semantic errors to diagnostics.

- **Fix:** compare the final member names, flags included, and report NURU_S001.

- **Fix:** one walk that returns the segment and its binding as one record.

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27 · Implement task 683 in the claimed worktree.
- Confirmed the optional-state reset against positional indexing in the matcher, the separate raw checks and the parallel binding walks before editing.
- Kept public PatternParser errors and their source spans. Generator extraction requests syntax only. Both consumers use the same ordering, name, alias, separator and catch-all rules.
- Corrected the second-optional fixture to give --mode its own value. Fixed two TWA0023 lambda names so the existing raw parser tests could run standalone.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:09:26Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 7ca93ba3-e9dc-4858-af96-7dc527950005, max-turns 200, artifacts verdict.json — 2026-12-27T08:14:36Z
- 2026-12-27 · Round 1 fixes. M1 checks matcher locals separately from generated command properties and shares option naming with the emitter. M2 filed timewarp-ganda task 954 (published at 05c2737). M3 reports the first required segment per misplaced optional. M4 aligns runtime messages and documentation with the shared rules. M5 expands the test record below.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:30:49Z
- 2026-12-27 · Integrated origin/master c1fd6a8b9. Count fluent pattern errors in the affected app while retaining its tracing and logging context. Keep the complete task log.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:35:38Z
- Conflict: verify found origin/master (c1fd6a8b9) conflicting in source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T08:30:53Z

## Results

Fluent and attribute routes now pass through the same model checks before emission. Invalid routes report diagnostics for ambiguous positional order, duplicate aliases and colliding generated members, including flags. Valid apps and valid neighboring attribute endpoints still emit. Each endpoint property now supplies its segment and binding together, including inherited group options and derived operation members. Endpoint validation now checks actual matcher locals and only checks generated command properties when the handler emits them. A misplaced optional produces one NURU_S006 even when several required segments follow.

Before upgrading Ganda from TimeWarp.Nuru 4.0.0-beta.31, address [timewarp-ganda task 954](https://github.com/TimeWarpEngineering/timewarp-ganda/blob/master/kanban/to-do/954-remove-ambiguous-optional-positionals-from-workspace-repo-add-and-update/task.md). Both `workspace repo add` (Path, Title) and `workspace repo update` (Title, Path) currently declare two optional positionals and will fail compilation with NURU_S002.

### Review disposition

- Accepted exceptions after 2 rounds at effort 3 with the general reviewer. No finding is open.
- Fixed: M1 and M2 (bug), M4 and M5 (suggestion), M3 (nit).
- Wontfix nits: M6 and M7 need setups no org repo has. M8 follows from checking routes in `ModelValidator`. M9 covers `documentation/user/features/routing.md:446` and `documentation/user/guides/best-practices.md:19`, which recommend two optional positionals. NURU_S002 already rejected those before this task.
- Reasons are in `review/disposition.md`. Round results are in `review/round-1/` and `review/round-2/`.

### How to validate

- Smoke with `./bin/dev build` and the focused `./bin/dev test` files below. Expect NURU_S006 after an optional followed by a required positional or literal, NURU_S002 for a second optional, and NURU_S001 for colliding command members. Check that the invalid routes are absent from generated source.
- `./bin/dev build` passed after correcting naming and conditional-expression diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-81-raw-catchall-diagnostic.cs` passed 9 tests after the fixture correction.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-79-binding-attribute-diagnostics.cs` passed 5 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-05-consecutive-optionals.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-17-duplicate-option-aliases.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-20-raw-catchall.cs` passed 8 tests after the naming correction.
- `ganda repo audit --fix` passed 48 checks with no failures. Warnings covered one unreadable live-task store and 104 unmatched written paths.

#### Round 1 fixes

- Smoke with `ganda runfile cache --clear` (407 entries cleared), then `./bin/dev build` (passed after fixing RCS1146). Run the files below together in one `./bin/dev test` call.
- Expect a flag named force to conflict with a value option bound to Force. Expect Output and OutputPath to coexist when the latter uses --output. Check that a second optional still reports NURU_S002 after intervening literals.
- Three standalone fixtures needed TWA0023 naming corrections and one also needed an RCS1238 conditional rewrite. Reran those three together after the fixture fixes.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-81-raw-catchall-diagnostic.cs` passed 10 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-59-referenced-operation-endpoints.cs` passed 9 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-03-optional-parameters.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-04-duplicate-parameters.cs` passed 6 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-06-catchall-position.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-07-catchall-optional-conflict.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-09-end-of-options.cs` passed 12 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-12-error-reporting.cs` passed 30 tests.
- `./bin/dev test tests/timewarp-nuru-tests/group-options/group-options-01-basic.cs` passed 18 tests.
- `./bin/dev test tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-groups.cs` passed 11 tests.
- `./bin/dev test tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-initializers.cs` passed 8 tests.
- `./bin/dev test tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-shapes.cs` passed 8 tests.
- `./bin/dev test tests/timewarp-nuru-tests/auto/operation-endpoint-derivation.cs` passed 14 tests on rerun.
- `./bin/dev test tests/timewarp-nuru-tests/auto/operation-endpoint-dispatch.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/auto/operation-camelcase-members.cs` passed 6 tests on rerun.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-33-json-args.cs` passed 15 tests.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-34-json-bind-invoke.cs` passed 10 tests on rerun.
- `ganda repo audit --fix` passed 47 checks with no failures. Three notices covered task 681 in another live walk, one unreadable task store and 104 unmatched written paths.

#### Integration with origin/master c1fd6a8b9

- Smoke with `./bin/dev build` (passed), then run the five files below together in one `./bin/dev test` call.
- Expect invalid fluent apps to produce pattern diagnostics without emitting code. A separate valid app still emits. Excluded apps retain logging and RunAsync diagnostic context.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-81-raw-catchall-diagnostic.cs` passed 10 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs` passed 7 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-26-constructor-dependency-resolution.cs` passed 6 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-58-nuru056-per-run-scoped.cs` passed 4 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-72b-run-async-not-intercepted-closures.cs` passed 10 tests.
- `ganda repo audit --fix` passed 48 checks with no failures. Warnings covered one unreadable live task store and 104 unmatched written paths.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
