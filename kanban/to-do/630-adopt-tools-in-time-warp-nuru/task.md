# Adopt .tools in TimeWarp.Nuru

## Description

Carry out the scoped adoption recommended in Nuru task 629. Start with feedback to the specification, add native backwards-compatible DevCli discovery, then pilot migration in Nuru.

## Checklist

- [ ] Prepare upstream feedback for owner approval in task 630-001.
- [ ] Add DevCli configuration discovery and classification in task 630-002.
- [ ] Verify a reversible Nuru pilot in task 630-003.

## Related work

- Research: Nuru task 629, `report/analysis.md`.
- Shared contract and rollout: TimeWarpEngineering/timewarp-flow tasks 265 and 266.
- Ganda compatibility: TimeWarpEngineering/timewarp-ganda tasks 878 (configuration), 879 (audit baselines), and 880 (optional hooks).

Keep ecosystem-managed paths and `tools/` source in place. Expand rollout only after the pilot verifies compatibility, CI, attestation, and rollback.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-18)
