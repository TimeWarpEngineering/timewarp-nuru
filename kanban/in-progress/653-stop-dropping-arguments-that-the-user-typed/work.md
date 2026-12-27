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

## Results

Nuru preserves absolute paths and rejects undeclared flat options such as `--dry-rnu=true` before a deploy handler can run. Only configured apps consume `--Section:Key=value`. Declared `--name:value` options still bind. The generator now detects configuration dependencies on services, handlers and behaviors even when their constructors live in a referenced assembly.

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
