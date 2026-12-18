# Review of the .tools directory specification and TimeWarp impact

Original review from 2026-12-18, before filing this task.

## My recommendation

**I support the `.tools/` specification. I would have TimeWarp participate in its development and add native support to our own tooling, while deferring a wholesale repository migration.**

We have an opportunity to influence this convention because we are both consumers and producers of developer tooling.

## 1. Review of the proposal

The [tools-dir specification](https://github.com/tools-dir/spec/blob/main/spec.md) is currently **0.1-draft**. Its central idea is to consolidate tool-owned repository resources into a shared namespace.

```text
.tools/
├── aspire/
├── claude/
├── codex/
├── ganda/
├── opencode/
└── vscode/
```

Each tool owns its directory and determines its internal structure.

### What I like

- **Namespace consolidation.** Adding another development tool no longer requires another root directory.
- **Clear ownership.** Removing a tool becomes easier when its resources are colocated.
- **Incremental adoption.** Tools can support their existing locations during migration.
- **Native discovery.** The specification discourages symlinks and wrapper scripts.
- **Respect for project semantics.** Files such as `Directory.Build.props`, `Directory.Packages.props` and `global.json` remain where they belong.

### Where I think it needs work

| Concern | My feedback |
|---|---|
| Discovery | Define how tools locate the repository root when invoked from a subdirectory. |
| Worktrees | Explicitly support linked Git worktrees, including those where `.git` is a file. |
| Precedence | Establish a recommended default when legacy and new locations coexist. |
| Shared resources | Address configuration and instructions consumed by multiple tools. |
| Source control | Provide guidance for separating committed configuration from local machine state. |
| Naming | Establish conventions for products, vendors, tool suites and naming collisions. |
| Migration | Define how tools should handle conflicting configurations and older versions. |

The shared-resource question is particularly relevant to us. We deliberately share instructions between multiple AI harnesses. The [FAQ](https://github.com/tools-dir/spec/blob/main/faq.md) favors individual tool ownership, which leaves this use case unresolved.

Adoption is still early. The [published adopter list](https://github.com/tools-dir/spec/blob/main/projects.md) currently identifies ImgForge and nmbl.

## 2. Impact on TimeWarp.Nuru

I audited the current `master` checkout. We have **nine tracked hidden root directories containing 58 files**.

| Directory | Files | Purpose | Migration feasibility |
|---|---:|---|---|
| `.agent/` | 38 | Shared instructions and historical reports | Medium |
| `.aspire/` | 1 | Aspire AppHost configuration | Upstream dependency |
| `.claude/` | 2 | Claude instructions and agent configuration | Upstream dependency |
| `.config/` | 1 | .NET local tool manifest | Upstream dependency |
| `.githooks/` | 6 | Git lifecycle hooks | Medium |
| `.github/` | 2 | CI workflow and composite action | Low |
| `.opencode/` | 4 | Instructions, commands and configuration | Upstream dependency |
| `.timewarp/` | 3 | DevCli configuration and audit baselines | High, with coordinated changes |
| `.vscode/` | 1 | Workspace automation | Upstream dependency |
| **Total** | **58** | | |

The three tracked root dotfiles, `.editorconfig`, `.envrc` and `.gitignore`, should remain in place.

### A surprising finding

**36 of our 58 hidden-directory files are historical reports under `.agent/workspace/`.**

That is 62% of the inventory.

Our current convention already puts analysis reports in kanban task directories. The legacy workspace is therefore a separate cleanup opportunity, independent of this specification.

There is a complication. Five historical reports are grandfathered into our line-cap audit baseline. Moving them without accounting for the audit's path-based checks could introduce violations.

### What we can actually consolidate

| Scenario | Hidden root directories | Reduction |
|---|---:|---:|
| Current Nuru | 9 | — |
| Move `.timewarp/` alone | 9 | 0% |
| Consolidate `.timewarp/` and `.githooks/` | 8 | 11% |
| Also consolidate `.agent/` | 7 | 22% |
| All except `.github/`, assuming upstream adoption | 2 | 78% |

The immediate cosmetic benefit is modest. The long-term benefit grows as more tools participate.

## 3. Impact across TimeWarpEngineering

I also surveyed the committed root directories of **31 locally available TimeWarpEngineering master checkouts**. These are local snapshots, so they may differ from the latest remote branches.

| Directory | Repositories | Prevalence |
|---|---:|---:|
| `.timewarp/` | 29 | 94% |
| `.vscode/` | 28 | 90% |
| `.github/` | 27 | 87% |
| `.githooks/` | 24 | 77% |
| `.config/` | 10 | 32% |
| `.agent/` | 8 | 26% |
| `.claude/` | 4 | 13% |
| `.opencode/` | 4 | 13% |
| `.memsearch/` | 4 | 13% |
| `.agents/` | 3 | 10% |
| `.tools/` | 0 | 0% |

There are no existing tracked root `.tools/` directories in those repositories. I also found no conflicting `.tools/` convention in the surveyed ignore files and common tooling paths.

**Our biggest opportunity is Ganda and DevCli.** We control a substantial portion of what gets added to our repository roots.

## 4. Impact on our own tooling

### `.timewarp/` is already our version of this idea

We have effectively implemented a vendor-specific namespace.

Across the surveyed repositories, it contains the following resources.

| Resource | Repositories |
|---|---:|
| `suppression-baseline.json` | 26 |
| `dev.jsonc` | 20 |
| `ganda.jsonc` | 17 |
| `line-cap-baseline.json` | 14 |
| `region-annotations-baseline.json` | 2 |

I would favor separating these by product ownership.

```text
.tools/
├── devcli/
│   └── dev.jsonc
└── ganda/
    ├── ganda.jsonc
    ├── hooks/
    └── audit/
        ├── suppression-baseline.json
        ├── line-cap-baseline.json
        └── region-annotations-baseline.json
```

This would also allow organizations using our tooling to adopt the convention without acquiring a vendor-specific root directory.

### Required implementation changes

These are concrete dependencies identified during the audit.

| Component | Impact |
|---|---|
| [DevCli RepoConfigService](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/content/any/services/repo-config-service.cs#L23) | Hardcoded `.timewarp/dev.jsonc` discovery |
| [DevCli PullRequestBuildClassifier](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/content/any/services/pull-request-build-classifier.cs#L70) | Independently resolves the configuration path |
| Ganda RepoConfigService | Hardcoded `.timewarp/ganda.jsonc` discovery |
| Ganda local CI and version checks | Independently read DevCli configuration |
| Ganda audit checks | Hardcoded baseline locations and comparisons against origin |
| Ganda Git hooks | Installation and existing `core.hooksPath` settings |
| Ganda green-key manifests | Path-based build and attestation classification |
| Ganda VS Code integration | Generates and validates `.vscode/tasks.json` |
| Repository templates | Generated configuration and documentation |
| Agent skills | References to existing repository conventions |

The most consequential issue is **audit compatibility**. Our baselines are ratcheted against previously committed values. A naive rename could make an existing baseline appear newly introduced or missing.

We would need migration-aware baseline comparison.

### CI and attestation deserve special attention

Nuru already makes decisions based on directory names in:

- [GitHub workflow](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/.github/workflows/workflow.yml)
- [DevCli configuration](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/.timewarp/dev.jsonc)
- [Green-key manifest](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/tools/dev-cli/services/green-key-manifest.cs)

I would **never blanket-exclude `.tools/**` from CI or attestation**.

A documentation-only agent instruction and an executable Git hook have very different implications. Classification needs to operate at the tool or resource level.

## 5. What should stay where it is

Some existing conventions require upstream support before relocation makes sense.

| Directory | Reason |
|---|---|
| `.github/` | GitHub Actions requires [workflow discovery in `.github/workflows`](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax). |
| `.vscode/` | VS Code's normal [folder workspace discovery](https://code.visualstudio.com/docs/editing/workspaces/workspaces) uses this location. |
| `.config/` | The [.NET local tool manifest](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-install) follows established discovery conventions. |
| `.claude/` | Preserve harness discovery until native support exists. |
| `.opencode/` | Preserve harness discovery until native support exists. |
| `.aspire/` | Preserve AppHost discovery until native support is verified. |

I would also retain our existing **`tools/`** directory. It contains 36 tracked files implementing developer tools, including our DevCli.

There is a useful distinction here.

- `tools/` contains developer tooling source code.
- `.tools/` contains repository-specific configuration and resources consumed by developer tooling.

## 6. Feedback I would submit upstream

Our experience makes us particularly well positioned to contribute to four areas of the specification.

### A. Worktree discovery

Our task-per-worktree architecture makes this essential. Every linked worktree should resolve its own repository-local configuration, including when Git metadata lives elsewhere.

### B. Shared agent resources

Multiple harnesses consume the same project knowledge. The specification should describe how shared instructions can coexist with individually owned harness configuration without duplication.

### C. Migration and precedence

I would propose a recommended discovery order:

1. Explicitly supplied configuration.
2. `.tools/<tool-name>/`.
3. Legacy repository location.
4. User configuration and defaults, according to existing tool semantics.

When conflicting repository configurations exist, emit a diagnostic. Avoid silently combining them.

### D. Trust and executable resources

A `.tools/` directory may contain executable hooks, AI instructions, MCP server configurations and build automation.

The specification should make clear that discovery does not imply trust and that moving resources must preserve existing trust boundaries.

## 7. Recommended TimeWarp adoption plan

| Priority | Action | Owning repository |
|---|---|---|
| 1 | Contribute worktree, shared-resource and migration feedback upstream | tools-dir/spec |
| 2 | Define our cross-repository directory convention in an RFC | timewarp-flow |
| 3 | Add backward-compatible `.tools/devcli/` discovery | timewarp-nuru |
| 4 | Add `.tools/ganda/` discovery and migration-aware audit support | timewarp-ganda |
| 5 | Pilot configuration and hook migration in one repository | timewarp-nuru |
| 6 | Update templates, skills and automated migration tooling | timewarp-ganda / timewarp-flow |
| 7 | Roll out across the organization after compatibility is proven | Organization-wide |

I would maintain legacy discovery for existing consumers and introduce a deliberate migration command. New repositories could adopt the new convention once the ecosystem is ready.

## Bottom line

I think the proposal is addressing a legitimate problem, and **TimeWarp should be an early participant**.

We already recognize the problem through `.timewarp/`, our shared agent instructions, centralized tooling and repository automation. This specification gives us an opportunity to align those practices with a broader ecosystem convention.

The strongest argument for adoption is that we can prevent future root-directory proliferation across our entire organization and every repository that consumes our tools.

The strongest argument against immediate migration is the compatibility cost relative to today's achievable reduction.

**My vote is to support the specification, contribute to its design, implement backward-compatible discovery, and migrate incrementally.**

This was a read-only review. No repositories were modified, tasks filed or upstream comments posted.
