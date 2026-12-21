# Fix DevCli source for TWA0023 beta.23 consumers

## Description

Fix the 26 TWA0023 errors in C# content files shipped by TimeWarp.Nuru.DevCli 4.0.0-beta.26 when a consumer compiles them with TimeWarp.SourceGenerators 1.0.0-beta.23. Rename identifiers in the shipped source so they satisfy the type-stem rule without changing behavior or public contracts. Consumers such as Flexbox 171 and Mediator 055 compile these package content files as part of their dev CLI and currently fail with warnings treated as errors.

## Checklist

- [x] Reproduce and fix all 26 TWA0023 diagnostics across the eight affected DevCli content files; do not suppress or downgrade the analyzer.
- [x] Validate the shipped content under TimeWarp.SourceGenerators 1.0.0-beta.23 with warnings treated as errors, including a representative consumer compile or the DevCli content compile harness.
- [x] Keep this task scoped to DevCli source and necessary tests/docs. No need to bump Nuru's own SourceGenerators or bootstrap pin unless validation proves it is required.
- [x] Run the normal repo audit/build/CI gates and follow audit fixes, including released-version policy. If a package release is needed, leave it to the normal beta release workflow; do not publish manually.

## Session

- Created: 01a29936-4993-7e21-b429-261f61f634d1 (2026-12-21)

## Notes

Affected beta.26 package files reported by consumers: `services/ci-run-promotion.cs` (8), `services/dev-doctor-runner.cs` (9), `services/packable-project-service.cs` (3), `services/dev-audit-checks.cs` (2), `services/dev-doctor-nuget-checks.cs` (1), `endpoints/benchmark-run-command.cs` (1), `endpoints/check-version-command.cs` (1), and `endpoints/release-command.guards.cs` (1). The package source is owned here under `source/timewarp-nuru-devcli/content/any/`. No analyzer suppression is in scope. After merge, consumers need a DevCli beta containing these source fixes.
