## Goal (implementer restatement)

Stop dropping arguments that the user typed.

- RR-gen-model-03. Let HasConfiguration also come from constructor dependencies in ServiceDefinition, HandlerDefinition and BehaviorDefinition so a service in a referenced library counts.
- Keep the syntax search for types that runtime DI or the mediator builds unseen.
- RR-surface-01. Emit removal of configuration arguments only for an app that has configuration.
- Keep the rewrite of a declared `--name:value`.
- Delete the slash form in all apps so a Linux path is never read as a setting.
- Consider dropping only names that contain `:` so `--dry-rnu=true` is still an unknown option.
- Pass the surface-01 argument table as test cases.
- Stop rewriting the random-argument test input to avoid this.
- Check each place against the review snapshot, change only what the card names and stop before a release.

## Session

Implementing task 653 in its claimed worktree.

Checked the current emitter, syntax locator, startup branch, routing tests and task 643 surface table. The syntax locator still covers runtime DI and mediator dependencies. The model adds per-app detection for constructors in referenced assemblies. The configured-app filter now requires a hierarchical key and an equals sign. This intentionally changes flat overrides so a misspelled safety flag cannot silently run a command. The fuzz walk keeps its stdin guard and disambiguates dash-prefixed positional values.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:17:37Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ca2e9239-31e6-4cac-b709-04dd2bc9efca, max-turns 120, artifacts verdict.json — 2026-12-27T00:23:14Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:34:35Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:39:19Z
- Conflict: verify found origin/master (c9188f689) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T00:34:42Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:44:32Z

## Results

Nuru preserves absolute paths and rejects undeclared flat options such as `--dry-rnu=true` before a deploy handler can run. Only configured apps consume undeclared `--Section:Key=value` before `--`. Flat and slash overrides were intentionally removed. Raw catch-alls still receive every override, and flat tokens reach only the handler. Declared `--name:value` options still bind. The generator now detects configuration dependencies on services, handlers and behaviors even when their constructors live in a referenced assembly.

### How to validate

Smoke the deploy and open routes in routing-37 with the six inputs from task 643. Expect all three misspelled deploy options to exit 1 without handler output and all three paths to reach open unchanged. Run generator-52 to check that the same service in source and in a library enables full configuration. Expect no configuration list for a plain app.

- `./bin/dev build` passed with zero warnings and errors after fixing naming and comment diagnostics.
- `./bin/dev test` ran the following files together in order after correcting fixture names and fitting the library check into the existing service test.
- `tests/timewarp-nuru-tests/configuration/configuration-02-cli-overrides.cs` passed 6.
- `tests/timewarp-nuru-tests/generator/generator-52-configuration-detection.cs` passed 16.
- `tests/timewarp-nuru-tests/routing/routing-33-json-args.cs` passed 15.
- `tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs` passed 19.
- `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` passed 4 with one existing task 497 conversion skip. Pinned walks ran with opt-in exploration off.
- `tests/timewarp-nuru-tests/routing/routing-42-option-equals-and-end-of-options.cs` passed 9.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices covering a live task, a task store read and unmatched paths.

#### Round 1 fixes

Smoke `tail --Tail:Lines=40` and `tail --lines=40` on the configured raw route. Expect both tokens unchanged and only the hierarchical key to set configuration. Run routing-37 standalone and expect `deploy prod --Section:Key=value` to fail before dispatch. In generator-52 expect full configuration and an override list for a referenced service, direct-invoke endpoint with `IOptions<T>`, and behavior with `IConfiguration`.

M1–M3 update the injection, raw and colon tests. M4 links routing and migration guidance to the override rule and records the breaking change in the changelog. M5 checks the referenced constructors. M6 distinguishes compilation-wide syntax detection from per-app model checks in the generator comments.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test <files>` ran the following files sequentially. The first glob also passed a settings JSON file to the compiler in error. Excluded that fixture and reran only the four affected C# files after fixing file length, comment placement and parameter naming diagnostics.
- `tests/timewarp-nuru-tests/configuration/configuration-01-validate-on-start.cs` passed 5.
- `tests/timewarp-nuru-tests/configuration/configuration-02-cli-overrides.cs` passed 6.
- `tests/timewarp-nuru-tests/generator/generator-13-ioptions-parameter-injection.cs` passed 5.
- `tests/timewarp-nuru-tests/generator/generator-14-options-validation.cs` passed 5.
- `tests/timewarp-nuru-tests/generator/generator-52-configuration-detection.cs` passed 17.
- `tests/timewarp-nuru-tests/generator/generator-77-endpoint-handler-ioptions.cs` passed 5.
- `tests/timewarp-nuru-tests/routing/routing-12-colon-filtering.cs` passed 11.
- `tests/timewarp-nuru-tests/routing/routing-24-enum-option-parameters.cs` passed 10.
- `tests/timewarp-nuru-tests/routing/routing-33-json-args.cs` passed 15.
- `tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs` passed 19.
- `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` passed 4 with one existing task 497 skip. Random exploration was off.
- `tests/timewarp-nuru-tests/routing/routing-42-option-equals-and-end-of-options.cs` passed 9.
- `tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs` passed 19.
- `tests/timewarp-nuru-tests/routing/routing-45-binding-strictness.cs` passed 20.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one live task whose store could not be read and 104 unmatched paths.

#### Verify conflict fix

Merged origin/master at c9188f689 into task 653 and kept the task branch's updated validation and review history. Compare the Unreleased section with both parents. Expect the task 653 override warning and the DevCli test runner change together. Verified that every line from each parent changelog remains in order.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/{green-key-01-rules,pull-request-build-01-classifier}.cs` ran both files sequentially.
- `tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 16.
- `tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` passed 23.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices about task 654, a task store read failure and 104 unmatched paths.

#### Round 2 fix (M7)

Corrected the agent invocation guide to match how Nuru handles slash-prefixed values. Smoke the `deploy {env}` route with each spelling below. Expect `--json-args={}` and `--json-args:{}` to exit 1. Expect `/json-args={}` and `/json-args:{}` to reach the handler unchanged and exit 0.

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-33-json-args.cs` passed all 15 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one task store read failure and 104 unmatched paths.

### Review

- Round 1, effort 2, axis general, reviewed `ea07cf0ac`. Not dispositioned. Open: 3 bugs (M1, M2, M3), 2 suggestions (M4, M5), 1 nit (M6).
- M1 to M3 are existing test files the recorded run did not include: generator-13 fails 2 of 5, routing-43 fails 1 of 18, and routing-12 fails 3 of 11 when run alone.
- The restatement matches the task. No misread.
- Round 2, effort 3, axis general, reviewed `848ee2d66`. Not dispositioned. Fixed: M1 to M6. Open: 1 suggestion (M7), `documentation/user/features/agent-invocation.md:155` still says `/json-args=` and `/json-args:` exit 1.
- Round 3, effort 1, axis general, reviewed `cf0af3790`. M7 is fixed and there are no new findings.
- Disposition: clean after 3 rounds. Final counts, all fixed: 3 bugs, 3 suggestions, 1 nit. Open: 0. Wontfix: 0. Records are in `review/review-framework.md` and `review/round-N/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7
- Round 3: Done
