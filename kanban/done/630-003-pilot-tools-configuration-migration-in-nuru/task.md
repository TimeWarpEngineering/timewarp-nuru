# Pilot .tools configuration migration in Nuru

## Description

Pilot the opt-in migration in Nuru once a usable DevCli version with task 630-002 support and a compatible Ganda version are available. The external prerequisites are the Flow contract in TimeWarpEngineering/timewarp-flow task 265 and config and audit support in TimeWarpEngineering/timewarp-ganda tasks 878 and 879. If hooks are included, require Ganda task 880 support first. Feed observed outcomes into Flow rollout task 266.

## Depends on

- 630-002

## Checklist

- [x] Record current tool versions, tracked paths, effective configuration, audit baseline comparisons, and a rollback procedure. Migrate only resources with compatible consumers across local and CI workflows.
- [x] Move supported DevCli and Ganda configuration and applicable audit baselines to the agreed tool namespaces. Verify baseline comparisons preserve inherited entries and ratchets. Keep ecosystem-managed paths, shared instructions, and `tools/` source where they are. Move hooks only if the optional migration can preserve existing `core.hooksPath` and trust behavior.
- [ ] Verify clean and linked worktrees, build and test, local and hosted audit, and CI and green-key decisions for config, executable resources, and documentation changes. Verify attestation parity and avoid a blanket `.tools/**` exclusion.
- [x] Exercise rollback against the original paths and tool versions in a scratch worktree. Record the files and settings restored, test evidence, and rollout constraints.

## Notes

Research: Nuru task 629. Wait for compatible DevCli and Ganda releases before relocating paths.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-18)
