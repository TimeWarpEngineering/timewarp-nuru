# Repository review scope

- Trigger: ganda repo review (comprehensive), 2026-12-23
- Repository: TimeWarpEngineering/timewarp-nuru
- Source checkout: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-nuru/master (branch master)
- Host task: 643 (kanban/to-do/643-repository-review-of-timewarp-nuru)

## Snapshot identity

- Reviewed revision: 6459de92ad4567ac893c0b4f7af8f38f1ab3ad7c
- Local change identity: e69de29bb2d1d6434b8b29ae775ad8c2e48c5391
- Excluded host folder: kanban/to-do/643-repository-review-of-timewarp-nuru
- Host checkout (not the reviewed snapshot): /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-nuru/task-643-repository-review-of-timewarp-nuru at 61681cec19e218680f6f8474b611bd238094c9a2

Identity and changed paths are the Flow 253 identity and per-path commands, run in the source
checkout with `<sha>` = the reviewed revision and `<host>` = the excluded host folder.

## Changed paths

- none

## Boundaries

One unit per row, reviewed in this order (risk first: consumer-visible correctness, then release
tooling, then supporting material). Paths are relative to the source checkout. `an/` stands for
`source/timewarp-nuru-analyzers/`. File counts are tracked `.cs` files unless noted; line counts are
`wc -l`.

| # | Slug | Paths | Size | Why this rank |
|---|------|-------|------|---------------|
| 1 | `emit` | `an/generators/emitters/`, `an/generators/nuru-generator*.cs`, `an/generators/dependency-graph-builder.cs` | 56 files, 13,035 lines | Writes the code that runs in every consumer app |
| 2 | `extract` | `an/generators/extractors/`, `an/generators/interpreter/`, `an/generators/type-syntax-resolver.cs` | 52 files, 11,310 lines | Turns consumer source into the model; an error here is a wrong or missing route |
| 3 | `core` | `source/timewarp-nuru/` except the `repl` paths below | 69 files, about 5,700 lines | Public runtime API: app, builder, invocation, scopes, telemetry, converters, capabilities |
| 4 | `hosts` | `source/timewarp-nuru-daemon/`, `source/timewarp-nuru-mcphost/`, `source/timewarp-nuru-search/`, `source/timewarp-nuru-mcp/` | 48 files, 6,095 lines | Concurrency, sockets, protocols, SQLite; the first three are published |
| 5 | `parsing` | `source/timewarp-nuru-parsing/`, `an/validation/`, `an/diagnostics/`, `an/global-usings.cs`, `an/AnalyzerReleases.*.md` | 56 files, 5,318 lines | One grammar compiled into two assemblies, and the diagnostics built on it |
| 6 | `package` | Every `source/**/*.csproj`, `source/timewarp-nuru-build/`, `source/timewarp-nuru-devcli/build/`, `source/Directory.Build.*`, root `Directory.*.props`, `Directory.Build.targets`, `msbuild/`, `global.json`, `nuget.config`, `timewarp-nuru.slnx`, `BannedSymbols.txt`, `.editorconfig`, `runfiles/`, `tests/devcli-consumer-check/` | about 35 files of all kinds | What ships in each nupkg, the JSON context task, dependency edges, friend grants |
| 7 | `repl` | `source/timewarp-nuru/repl/`, `source/timewarp-nuru/completion/` (with the four shell templates), `source/timewarp-nuru/options/repl-options.cs`, `source/timewarp-nuru/logging/`, `tools/nuru-key-bindings/` | 65 files, 8,365 lines, 4 templates | Large stateful input code and rendered shell scripts |
| 8 | `devcli` | `source/timewarp-nuru-devcli/content/` | 69 files, 8,820 lines | Source shipped into other org repos; release and publish guards |
| 9 | `gen-model` | `an/generators/locators/`, `an/generators/models/`, `an/generators/ir-builders/` | 67 files, 5,138 lines | Small declarative files; equality and incrementality, likely deletions |
| 10 | `ci-tool` | `tools/dev-cli/`, `.github/`, `.tools/timewarp/dev-cli/dev.jsonc` | 30 files, 5,351 lines, plus YAML | Repo-only pipeline: stages, green-key ledger, publish |
| 11 | `surface` | `tests/` (except `devcli-consumer-check`), `samples/`, `benchmarks/`, `spikes/`, `skills/`, `documentation/`, `readme.md`, `changelog.md`, `glossary.md`, `.agent/` | about 1,000 files | Sampled only: test gaps for boundaries 1 to 10, sample correctness, documentation drift |

Shared seams, and the boundary that owns the finding when one crosses it:

- Emitted text naming a runtime member: `emit` owns the emitter side. `core` and `hosts` own the
  member's behavior.
- Parsing source compiled into `timewarp-nuru` and `timewarp-nuru-analyzers`: `parsing` owns the code,
  `package` owns the `Compile Include` and its consequences.
- `source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs`: `devcli` owns the code,
  `package` owns whether its list matches what is packed.
- A finding that needs both sides goes to synthesis as `RR-x-NN`.

### Out of scope

- `kanban/`: task history. Read only through `ganda why`.
- `artifacts/`, `source/timewarp-nuru/generated/`, `bin/`, `obj/`: ignored by git, so not part of the
  snapshot. Generated files there may be read as evidence of what an emitter writes, with the file
  date stated (see `inventory.md`, Generated output).
- `assets/`: images.

## Budgets

The live table is in `state.md`. The inventory unit changed two seeded limits:

- Boundary reviews: 6 to 11. `source/` and `tools/dev-cli/` hold about 515 `.cs` files and 68,000
  lines. Six reviewers at 40 files each reach at most 240 files.
- Files per boundary reviewer: 40 to 70. The largest code boundary has 69 files. `surface` is the
  only one that cannot be read in full, and it is a sample by design.

Planned units after this one: 11 boundary reviews, 1 synthesis, up to 2 challenge rounds, 1
disposition, 1 recommendations. That is 16, inside the launcher limit of 24. A boundary reviewer that
runs out reads its files in the order public API, failure paths, then the rest, and records what it
skipped in `coverage.md`.

Status: complete
