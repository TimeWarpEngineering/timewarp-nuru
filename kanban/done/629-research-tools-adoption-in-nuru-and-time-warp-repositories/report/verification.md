# Adoption research verification

## Scope and method

The [original review](analysis.md) records the 31-checkout inventory and the initial recommendation. This follow-up checked the current public draft, cross-checked the inventory in TimeWarp.Nuru, Ganda, Flow, and Architecture, and ran two discovery probes from a nested directory of a linked Git worktree in a disposable repository. No product code or configuration in the TimeWarp checkouts changed.

## Findings

- The [0.1 draft](https://github.com/tools-dir/spec/blob/main/spec.md) specifies one namespace per tool. Section 7 leaves linked worktree behavior undefined. Section 8 permits legacy paths and requires tools to document how they handle precedence and conflicts. The first upstream question is whether repository-relative discovery should start at the current linked worktree root. Shared agent resources and trust for executable resources remain questions for the specification.
- The four sampled repositories track `.timewarp/dev.jsonc`, both Ganda audit baselines, and root `.githooks/`, `.github/`, and `.vscode/` directories. None track a root `.tools/` directory. Nuru also uses root discovery for its .NET tool manifest, Aspire AppHost pointer, and Claude and OpenCode configuration. The Nuru agent guidance could move to the root `AGENTS.md` with both harness references repointed. The historical reports are separate from tool discovery, and five carry grandfathered line-cap entries tied to their current paths.
- DevCli probe. With malformed JSON only at `.tools/devcli/dev.jsonc`, the existing `dev check-version` reported that no package was configured. With the same malformed contents also at `.timewarp/dev.jsonc`, it reported a JSON parse error. The fixture had no packable projects and neither case reached a feed query.
- Ganda probe. `ganda config repo check-version` reported the linked worktree's `.timewarp/ganda.jsonc` path and default values with a configuration present only in the main worktree and at `.tools/ganda/ganda.jsonc` in the linked worktree. Adding the linked worktree's legacy file surfaced its distinct package marker, `Probe.Legacy`. The command ran without `--set`.
- Source review. Nuru's PR classifier resolves `.timewarp/dev.jsonc` independently of its main config service. Push workflow ignores and green-key exclusions are explicit path lists. Ganda's audit checks read the baselines at known paths and enforce path-based history. Local Git currently points `core.hooksPath` at `.githooks`. A change to any of these paths requires checking the relevant policy and call sites. The discovery probes exercised existing binaries only. CI jobs, audit runs, attestation generation, and proposed discovery behavior remain implementation verification.

## Recommendation and pilot criteria

Begin with backward-compatible DevCli and Ganda discovery and a written compatibility rule. Prefer an explicit override when the tool already supports one, then the new path, then the legacy path and existing defaults. Select a single configuration, diagnose conflicting copies, and treat an invalid preferred file as an error. Resolve paths from the active worktree, and apply existing trust rules to executable resources.

Pilot one config-only change in Nuru after compatible versions are available in local environments and CI. Require coverage for new-only, legacy-only, both present, invalid, and absent configuration in a linked worktree. Require equivalent package and PR-build decisions, passing push and PR CI, and deliberate audit and attestation results for the moved inputs before expanding the pilot. Keep established discovery paths, hook installation, and historical reports outside the first pilot.

Rollback the pilot by restoring the legacy file and removing the new copy if any supported runner fails discovery, package or build decisions change unexpectedly, the audit identifies a baseline regression, or green-key behavior differs from the expected input change. Retaining legacy support allows that rollback without downgrading the tools.
