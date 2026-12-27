## Session

- Implementation 2026-12-27 in the task 686 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:26:55Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:30:39Z
- Conflict: verify found origin/master (324d97b12) conflicting in source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs, tests/ci-standalone/run-standalone-tests.cs, tests/ci-tests/Directory.Build.props; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T09:27:03Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2bdf0e85-42b1-4d2b-97f9-6f6404b465f9, max-turns 200, artifacts verdict.json — 2026-12-27T09:34:16Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:38:31Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:45:17Z

## Goal (implementer restatement)

Read every builder call, or report it.

- **RR-extract-04:** Constructed: most DSL names are dispatched without the semantic check the Design region requires.
- **RR-extract-05:** Constructed: configuration the generator cannot read is dropped without a diagnostic.
- **RR-gen-model-02:** Constructed: `ConfigureServices((services, configuration) => ...)` does not compile when it uses the configuration.
- Check once, before the switch, that a call is a Nuru builder call.
- Read values with `GetConstantValue`, and report a diagnostic when there is no constant.
- Delete the `ConfigureServices` overload with two parameters, which no org app uses, or carry both names.
- **Done when** a reflection test proves that every public builder member is interpreted or reported.
- Keep a list of ConfigureServices bodies.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M8
- Round 3: Done
## Notes

Checked the findings against the claimed sources. The two-parameter ConfigureServices overload had no active callers. Removing it is a source compatibility change for anyone using it. The single-parameter overload now preserves each body in a separate generated method, including its parameter binding and local scope.

The reflection fixture exercises builder calls and compares distinct Roslyn method definitions with public overload counts. It also exercises the parent property and implicit conversion, checks the obsolete Services guard, and expects a receiver diagnostic for the non-generic endpoint completion overload. REPL settings other than AutoStartWhenEmpty still run in the runtime callback.

## Results

The interpreter reports unknown builder extensions with NURU_S999, checks the declaring type before dispatch, reads compile-time constants in route, help and REPL settings, and reports unsupported configuration. Unreadable endpoint filters fail the build. Named HTTP clients produce NURU052 under generated DI. Runtime DI replays all ConfigureServices callbacks in order. The unused two-parameter overload was removed.

### Review

- Round 1 (effort 3, roster general) reviewed ecf37ab64 on 2026-12-27. Six findings are open (1 bug, 4 suggestions, 1 nit) and one nit is `wontfix`. A fix pass is needed before disposition.
- M1 is the bug: a builder extension method from outside Nuru is skipped with no diagnostic. Before this change it reported NURU_S999.
- The restatement matches the task. No misread.
- Findings are in `review/round-1/`.
- Round 2 (effort 2, roster general) reviewed the fix delta at a1c47e411 on 2026-12-27. M1 to M6 are fixed and M7 stays `wontfix` (constructed trigger). One new suggestion, M8, is open, so a fix pass is needed before disposition.
- M8: the rewritten DataAnnotations example validates nothing in a handler and throws in a service, because the runtime DI container has no `IConfiguration`.
- Findings are in `review/round-2/`.
- Round 3 (effort 2, roster general) reviewed the documentation fix at 778d1f105 on 2026-12-27. M8 is fixed and there are no new findings.
- Disposition: `accepted-exceptions`. Final counts: 0 open, 7 fixed (1 bug, 5 suggestions, 1 nit), 1 `wontfix`.
- M7 (nit) is the exception. Its trigger is constructed: no org app passes an unsupported delegate form to `ConfigureServices` under generated DI.
- Findings are in `review/round-3/`.

### How to validate

Smoke by running the build and the three generator runfiles below together in one dev test invocation. Expect the generated app to resolve a dependency registered in a previous callback, retain constant options and examples, ignore unrelated fluent calls, and diagnose unreadable values. Expect every reflected builder overload to have coverage.

- `./bin/dev build` passed with no warnings or errors after fixing analyzer naming and formatting diagnostics.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-15-runtime-di.cs` passed 7 tests after correcting test identifiers and lambda style.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-40-with-example-non-literal-command.cs` passed 1 test.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed 3 tests after fixing test analyzer diagnostics.
- `tests/ci-standalone/run-standalone-tests.cs` is the CI runner with no standalone test guard. CI runs it.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered a live task store read failure and 103 unmatched written paths.

#### Verify fix pass

Merged origin/master at 9406bb63c into the task branch. Preserved semantic model selection in the declaration file and the single builder check before dispatch. Both branches used generator number 82, so builder coverage moved to 83. Both fixtures run standalone and are excluded from the shared CI assembly.

Smoke by running both files below in a single invocation. Expect cross-file registrations to retain their identity and every public builder member to be interpreted or diagnosed.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-82-registration-extraction.cs` passed 4 tests.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed 3 tests.
- `tests/ci-standalone/run-standalone-tests.cs` has no standalone test guard. CI runs the runner.
- `ganda repo audit --fix` passed 48 checks with zero failures. The live task store read failed and 103 written paths were unmatched.

#### Review fix pass

Addressed M1 through M6. The reflection fixture discovers fluent builders and their extensions across Nuru, Daemon and McpHost. It excludes REPL key binding builders and checks app and endpoint completion independently. Updated configuration examples, diagnostic guidance, upgrade notes and Design regions. M7 remains the review's recorded wontfix for unsupported delegate forms under generated DI.

Smoke by running the generator file below. Expect NURU_S999 naming AddShared for both a statement and a chained extension, no diagnostics on unrelated calls, and completion enabled in each independent app.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed all 4 tests after correcting three TWA0023 identifiers.
- `ganda repo audit --fix` passed 48 checks with zero failures. The live task store read failed and 103 written paths were unmatched.

#### Round 2 documentation fix (M8)

Removed the ineffective DataAnnotations example and corrected the best-practices guide. The configuration guide, builder reference and migration note now direct readers to handler injection and explain that runtime DI does not register `IConfiguration` for services. The validator runs when the selected command binds options. No runtime behavior changed.

Smoke by following the configuration links and comparing the validation example with `ServiceResolverEmitter.EmitOptionsBinding` and the existing generator-14 assertions. Expect an invalid timeout to throw before the handler runs, after a successful build. Checked the link targets and migration wording and confirmed the guides no longer recommend `BindConfiguration`. The snippets were inspected, not executed.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed all 4 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. The live task store read failed and 103 written paths were unmatched.
