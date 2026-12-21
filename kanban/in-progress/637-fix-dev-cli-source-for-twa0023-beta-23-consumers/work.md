# Work — 637 Fix DevCli source for TWA0023 beta.23 consumers

## Goal (implementer restatement)

- Goal: fix the 26 TWA0023 errors in C# content files shipped by TimeWarp.Nuru.DevCli 4.0.0-beta.26 when a consumer compiles them with TimeWarp.SourceGenerators 1.0.0-beta.23, by renaming identifiers in the shipped source so they satisfy the type-stem rule without changing behavior or public contracts.
- Reproduce and fix all 26 TWA0023 diagnostics across the eight affected DevCli content files; do not suppress or downgrade the analyzer.
- Validate the shipped content under TimeWarp.SourceGenerators 1.0.0-beta.23 with warnings treated as errors, including a representative consumer compile or the DevCli content compile harness.
- Keep this task scoped to DevCli source and necessary tests/docs. No need to bump Nuru's own SourceGenerators or bootstrap pin unless validation proves it is required.
- Run the normal repo audit/build/CI gates and follow audit fixes, including released-version policy. If a package release is needed, leave it to the normal beta release workflow; do not publish manually.

## Results

TimeWarp.SourceGenerators 1.0.0-beta.23 applies TWA0023 (type-stem identifiers) to lambda parameters, and the DevCli 4.0.0-beta.26 content raised 26 of them in eight files, which fails consumers (Flexbox, Mediator) that compile the content with warnings as errors. This renames those lambda parameters so each ends with its type stem (`p` → `packableProject`, `run` → `ciRunSummary`, `artifact` → `runArtifact`, `check` → `devAuditCheck` / `devDoctorCheck` / `selectedDevDoctorCheck`, `entry` → `devDoctorReportEntry`, `candidate` → `knownDevBenchmark`, `add` → `addXElement`, `iterationToken` → `iterationCancellationToken`, `failure` → `failureException`). No public member, parameter name, or behavior changes, and no analyzer is suppressed. The DevCli consumer check (`tests/devcli-consumer-check`) now compiles the content with `VersionOverride="1.0.0-beta.23"` for TimeWarp.SourceGenerators, so CI validates the shipped content under the generator consumers use; its own `program.cs` lambda (`services` → `serviceCollection`) is renamed for the same rule. Nuru's own SourceGenerators pin (beta.22) and bootstrap pin are unchanged: the repo build passes as is. `migration-notes.md` gains an entry for the next release after 4.0.0-beta.26. The package version is already 4.0.0-beta.27 (not a released tag), so a normal beta release ships the fix.

Reproduction before the fix: `dotnet build` in `tests/devcli-consumer-check` with the beta.23 override reported 26 TWA0023 errors across the eight content files named in the task (8 / 9 / 3 / 2 / 1 / 1 / 1 / 1) plus 1 in the harness `program.cs`.

### Gates

- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `dotnet build` in `tests/devcli-consumer-check` (SourceGenerators 1.0.0-beta.23, warnings as errors) — succeeded, 0 warnings (CI runs it in the samples stage).
- `./bin/dev test <11 files>` (one call) — 11 passed, 0 failed:
  - `tests/timewarp-nuru-tests/devcli/promotion-01-run-selection.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/promotion-02-artifact-selection.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/audit-03-pass-cache-and-subset.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/doctor-01-runner.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/doctor-02-endpoint.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/packable-projects-01-parse.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/packable-projects-03-parallel.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/check-version-04-endpoint-zero-package.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/release-01-guard-matrix.cs` — passed
  - `tests/timewarp-nuru-tests/devcli/benchmark-02-runner.cs` — passed
- `ganda repo audit --fix` — passes (45 passed, 3 skipped); `--fix` changed nothing. One non-blocking advisory, `task-live-dead-end`: task 604 not judged because `kanban/backlog/077-blazor-web-terminal-component.md` is a flat card; unrelated to this task, left alone. `released-version`: 4.0.0-beta.27 is not a release tag (pass).

### How to validate

Smoke:

```bash
cd tests/devcli-consumer-check && dotnet build
```

Expect: `Build succeeded.` with 0 warnings and no TWA0023, with TimeWarp.SourceGenerators 1.0.0-beta.23 restored for that project (see `obj/project.assets.json`). Reverting any one content rename makes the build fail with TWA0023 on that line.

Also: `./bin/dev test tests/timewarp-nuru-tests/devcli/doctor-01-runner.cs tests/timewarp-nuru-tests/devcli/promotion-01-run-selection.cs` — Expect: all pass (renames are behavior-neutral).

## Notes

- Every flagged identifier was a lambda parameter; beta.22 did not report them, beta.23 does.
- After merge, consumers need a DevCli beta (4.0.0-beta.27) through the normal release workflow; nothing was published by hand.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 59d9e69c-6b18-4098-bd07-e70cf3de11bf, max-turns 500, Done — 2026-12-21T18:27:56Z
