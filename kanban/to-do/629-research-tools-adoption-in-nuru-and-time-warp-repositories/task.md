# Research .tools adoption in Nuru and TimeWarp repositories

## Description

Evaluate the [tools-dir specification](https://github.com/tools-dir/spec/blob/main/spec.md) and determine whether TimeWarp should contribute to the draft, support `.tools/<tool>/` discovery in its own tools, or pilot a migration. Use Nuru as the first case and test how the findings apply across the TimeWarp fleet. The [original review](report/analysis.md) records the starting inventory and recommendation.

## Requirements

- Compare adopting native discovery, retaining existing paths, and migrating selected resources. Keep the existing `tools/` source directory distinct from the proposed `.tools/` resource directory.
- Verify current consumers and compatibility for Nuru DevCli, Ganda and its audit rules, Git hooks, CI and attestation, agent harnesses, .NET, Aspire, and VS Code. Include linked task worktrees and existing repositories.
- Evaluate precedence, conflicting configurations, inherited defaults, trust for executable resources, and audit baseline behavior. Identify upstream changes needed for any discovery paths TimeWarp cannot control.
- Deliver a research recommendation with supporting evidence and potential follow-up work by owner. Limit this task to research and findings.

## Checklist

- [x] Preserve the original review in the kitchen.
- [ ] Verify the draft's current scope and identify questions for upstream.
- [ ] Map Nuru paths and their consumers, then check the conclusions against representative TimeWarp repositories.
- [ ] Test discovery and migration assumptions in isolated worktrees and record CI, audit, and attestation effects.
- [ ] Document the recommended adoption scope, pilot and rollback criteria, and follow-up work.

## Session

- Created: 01a28665-e79a-7312-8099-77b8900cd94d (2026-12-18)
