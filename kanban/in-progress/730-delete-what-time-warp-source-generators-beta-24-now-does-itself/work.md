## Goal (implementer restatement)

Delete what TimeWarp.SourceGenerators beta.24 now does itself
- **Attribute copies:** the package emits an internal `TypeStemIdentifierAttribute` itself. Delete this repository's own internal copies (`type-stem-identifier-attribute.cs`). Uses of the attribute stay. When a project that uses it does not run the analyzer package, say so in `work.md` before choosing another way.
- **TWA0055 exemptions:** `NavigationManager.NavigateToCore`, `NavigationManager.SetNavigationLockState` and the `System.IO.TextWriter` methods `Write`, `WriteLine`, `WriteAsync`, `WriteLineAsync` and `Flush` are exempt in the package. Remove them from `dotnet_diagnostic.TWA0055.exempt_methods` in `.editorconfig`, with the comments that explain them. Keep every other entry. Delete the key when nothing is left.
- **`excluded_files`:** the option of TW0001 and TW0007 no longer exists. Where a section still sets it, use `severity = none` for that rule in the section when a build shows that it is needed, or delete the section. Update the comment.
Do not change the public `TypeStemIdentifierAttribute` that timewarp-architecture ships. Change nothing else. Build and run the affected tests. No release.
- source/timewarp-amuru-tools/type-stem-identifier-attribute.cs is missing
- source/timewarp-amuru/type-stem-identifier-attribute.cs is missing
- source/timewarp-dev-tools-state/features/inspector/type-stem-identifier-attribute.cs is missing
- source/timewarp-flexbox/analysis/type-stem-identifier-attribute.cs is missing
- source/timewarp-jaribu-testing-platform/type-stem-identifier-attribute.cs is missing
- source/timewarp-jaribu/type-stem-identifier-attribute.cs is missing
- source/timewarp-mediator/type-stem-identifier-attribute.cs is missing
- source/timewarp-nuru/attributes/type-stem-identifier-attribute.cs is missing
- samples/05-persistence/wasm/sample-05-wasm/features/display-preferences/type-stem-identifier-attribute.cs is missing
- source/timewarp-state/attributes/type-stem-identifier-attribute.cs is missing
- source/timewarp-taratibu-routines/type-stem-identifier-attribute.cs is missing
- source/timewarp-taratibu/type-stem-identifier-attribute.cs is missing
- source/timewarp-terminal/type-stem-identifier-attribute.cs is missing
- .editorconfig lacks "NavigationManager.NavigateToCore"
- .editorconfig lacks "NavigationManager.SetNavigationLockState"
- .editorconfig lacks "System.IO.TextWriter.Write"
- .editorconfig lacks "TW0007.excluded_files"
- .editorconfig lacks "TW0001.excluded_files"
Recheck first: in the claimed worktree, test those conditions again before changing anything. When they all hold already, change no product file and write `No product change: already current under repo change spec source-generators-beta24-cleanup` under ## Results.
Release: none. This wave publishes no package: do not bump <Version> for this change, cut a release, or wait for a feed. The task walk's audit still runs; when it bumps a version that was already released (its released-version fix), commit that bump with this change. That bump is not a publish.

## Session

2026-12-28. Rechecked all 18 conditions before editing. Only the Nuru internal copy remained. Directory.Build.props applies TimeWarp.SourceGenerators to Nuru and Directory.Packages.props pins beta.24. All five .editorconfig checks passed.

Removing the copy exposed CS0122 at six production uses and in nine standalone tests. Both compilations run the generator, but each needed its own import of TimeWarp.SourceGenerators. Once the test attributes resolved, TWA0023 required two lambda parameter renames in the host builder and problem renderer tests. Their assertions are unchanged.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T07:11:01Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3a3d1cac-4a97-49e2-b167-7ec47fa7e56f, max-turns 80, artifacts verdict.json — 2026-12-28T07:12:39Z

## Results

Nuru and its tests now use the internal TypeStemIdentifierAttribute emitted by TimeWarp.SourceGenerators beta.24. Removed the local definition and kept every attribute use and reason intact. The existing .editorconfig already met the cleanup requirements.

### How to validate

Smoke with `./bin/dev build`, then pass the files below together to `./bin/dev test`. Expect the existing Services guard and capabilities JSON round trip to pass, and the annotated routing, operation and MCP host fixtures to compile and pass without CS0122 or TWA0023.

- Rechecked the task paths and .editorconfig strings after deletion. All 18 conditions passed.
- `./bin/dev build` passed after importing the generated namespace, with zero warnings and errors.
- `./bin/dev test` ran the following files sequentially. The two TWA0023 fixes passed in a focused two-file rerun.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-04-schema-fidelity.cs` passed.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-06-json-member-bind-errors.cs` passed.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-07-host-builder-chain.cs` passed.
  - `tests/timewarp-nuru-mcphost-tests/mcphost-08-typed-id-schema.cs` passed.
  - `tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-initializers.cs` passed.
  - `tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-shapes.cs` passed.
  - `tests/timewarp-nuru-tests/auto/operation-endpoint-derivation.cs` passed.
  - `tests/timewarp-nuru-tests/builder/builder-01-services-property.cs` passed.
  - `tests/timewarp-nuru-tests/capabilities/capabilities-04-roundtrip.cs` passed.
  - `tests/timewarp-nuru-tests/routing/routing-36-problem-errors.cs` passed.
  - `tests/timewarp-nuru-tests/routing/routing-44-endpoint-file-directory-ip.cs` passed.
- `ganda repo audit --fix` passed 48 checks with zero failures. It reported warnings for task-live-dead-end (store read failed) and written-paths (32 unmatched paths). The released-version fix advanced beta.33 to beta.34. No package was published.

### Review

- Round 1, effort 1, roster `general`, reviewed at 8729e5e83.
- Findings: 0 bugs, 0 suggestions, 0 nits.
- Disposition: `clean`. The goal restatement matches the task.
- Files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
