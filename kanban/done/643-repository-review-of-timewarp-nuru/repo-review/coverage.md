# Coverage

`an/` stands for `source/timewarp-nuru-analyzers/`. The paths of each boundary
are in `scope.md`, Boundaries. Files read there only to check another boundary's finding do not count
as coverage.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| `an/generators/emitters/` | emit | examined | every file read |
| `an/generators/nuru-generator*.cs` | emit | examined | every file read |
| `an/generators/dependency-graph-builder.cs` | emit | examined | read in full |
| Emitted output, nuru `artifacts/generated/dev.cs/` | emit | sampled | about 550 of 10,524 lines, file dated 2026-12-22 |
| Emitted output, four ganda editions | emit | sampled | targeted searches; built with Nuru 4.0.0-beta.26, dated 2026-12-18 and 2026-12-22 |
| Generator, completion, routing and daemon tests | emit | sampled | read or searched only where a finding needed them |
| `an/generators/extractors/` with `builders/` | extract | examined | every file read |
| `an/generators/interpreter/` | extract | examined | every file read |
| `an/generators/type-syntax-resolver.cs` | extract | examined | read in full |
| Generator tests 31, 37, 40, 41 and 42 | extract | sampled | read or searched only where a finding needed them |
| Org repositories, trigger searches | extract | sampled | text searches of `master` checkouts, not a review of them |
| `source/timewarp-nuru/` hand-written `.cs`, except the `repl` paths and the next row | core | examined | every file read |
| `source/timewarp-nuru/telemetry/telemetry-behavior.cs` | core | sampled | changed after the boundary review; only the diff was read |
| `source/timewarp-nuru/internals-visible-to.g.cs` | core | skipped | generated list; its grants belong to `package` |
| Conversion, REPL scope, call context and daemon concurrency tests | core | sampled | read or searched only where a finding needed them |
| Org repositories, API use searches | core | sampled | text searches of `master` checkouts, not a review of them |
| `source/timewarp-nuru-daemon/` `.cs` | hosts | examined | every file read |
| `source/timewarp-nuru-mcphost/` `.cs` | hosts | examined | every file read |
| `source/timewarp-nuru-search/` `.cs` | hosts | examined | every file read |
| `source/timewarp-nuru-mcp/` hand-written `.cs` | hosts | examined | every file read; frozen project |
| `source/timewarp-nuru-mcp/internals-visible-to.g.cs` | hosts | skipped | generated list; its grants belong to `package` |
| Daemon, MCP host and search tests | hosts | sampled | read or searched only where a finding needed them |
| `documentation/user/features/served-apps.md`, readmes of the three published hosts | hosts | examined | read in full and compared with the code |
| Roslynk `master`, CLI host files | hosts | sampled | the one org consumer; three files read for triggers |
| `source/timewarp-nuru-parsing/` hand-written `.cs` | parsing | examined | every file read |
| `source/timewarp-nuru-parsing/internals-visible-to.g.cs` | parsing | skipped | generated list; its grants belong to `package` |
| `source/timewarp-nuru-parsing/readme.md` | parsing | examined | read in full |
| `an/validation/` | parsing | examined | every file read |
| `an/diagnostics/` | parsing | examined | every file read |
| `an/global-usings.cs`, `an/AnalyzerReleases.*.md` | parsing | examined | read in full |
| Lexer, parser and generator tests | parsing | sampled | read or searched only where a finding needed them |
| Pattern and analyzer documents | parsing | sampled | sections that describe the rules in RR-parsing findings |
| Org repositories, pattern and endpoint searches | parsing | sampled | text searches of `master` checkouts, not a review of them |
| All `source/**/*.csproj`, `source/Directory.Build.*` | package | examined | every file read; the two that changed were read again in drift pass 1 |
| `source/timewarp-nuru-build/` | package | examined | every file read |
| `source/timewarp-nuru-devcli/build/` | package | examined | read in full |
| Root props, targets, `msbuild/`, `global.json`, `nuget.config`, `timewarp-nuru.slnx`, `BannedSymbols.txt`, `.editorconfig` | package | examined | every file read |
| `runfiles/` | package | examined | every file read |
| `tests/devcli-consumer-check/` | package | examined | every file read; the three that changed were read again in drift pass 1 |
| Three `internals-visible-to.g.cs` files | package | examined | one compared with the current test files; the inventory records all three as one blob |
| Published packages `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` | package | examined | file list, nuspec and readme |
| Other published packages | package | skipped | not in the local package cache |
| `samples/` and `tests/` build files | package | sampled | the four top-level files, and those a finding needed |
| Org repositories | package | sampled | text searches of `master` checkouts, not a review of them |
| `source/timewarp-nuru/repl/` | repl | examined | every file read |
| `source/timewarp-nuru/completion/` with the four templates | repl | examined | every file read; bash and PowerShell scripts run, zsh and fish not installed |
| `source/timewarp-nuru/options/repl-options.cs`, `source/timewarp-nuru/logging/repl-logger-messages.cs` | repl | examined | read in full |
| `tools/nuru-key-bindings/` | repl | examined | every file read |
| REPL behavior on Windows and macOS | repl | unverified | not available to the reviewer |
| REPL and completion tests | repl | sampled | names, and the parts a finding needed |
| REPL and completion documents | repl | sampled | searched for the behavior in RR-repl findings |
| Org repositories, REPL and completion use | repl | sampled | text searches of `master` checkouts, not a review of them |
| `source/timewarp-nuru-devcli/content/`, files that did not change | devcli | examined | every file read |
| `source/timewarp-nuru-devcli/content/`, changed files, `build/`, `dotnet-dev-test-runner.cs` and the two new files in `services/` | devcli | sampled | changed or added after the boundary review; diffs read in part, no boundary review |
| `source/timewarp-nuru-devcli/content/any/release/` | devcli | sampled | added after the boundary review; about 120 of 754 lines read, no boundary review |
| `readme.md`, `dev-audit.md`, `dev-config.md`, `dev-doctor.md` of DevCli | devcli | examined | read and compared with the code |
| `dev-test.md`, `migration-notes.md` of DevCli | devcli | sampled | first part, a search for the attestation option, and the sections added by the drift |
| DevCli tests, `tests/timewarp-nuru-tests/devcli/` | devcli | sampled | file names, and test names in five files |
| DevCli behavior on Windows and macOS | devcli | unverified | not available to the reviewer |
| Org repositories, use of DevCli | devcli | sampled | text searches of `master` checkouts and `dev doctor` without `--fix`, not a review of them |
| `an/generators/locators/` | gen-model | examined | every file read; the small near-copies were read by comparison with one full file |
| `an/generators/models/` | gen-model | examined | every file read |
| `an/generators/ir-builders/` with `abstractions/` | gen-model | examined | every file read |
| Generator test 37 (caching) | gen-model | sampled | its Design region and assertions |
| Org repositories, trigger searches and CLI route lists | gen-model | sampled | text searches of `master` checkouts, and `--capabilities` of ganda and 26 dev CLIs, not a review of them |
| `tools/dev-cli/`, files that did not change | ci-tool | examined | every file read |
| `tools/dev-cli/endpoints/workflow-command*.cs` and the two changed `Directory.Build.props` | ci-tool | sampled | changed after the boundary review; only diffs read; three partial files moved to DevCli |
| `.github/` | ci-tool | examined | the workflow and the one local action |
| `.tools/timewarp/dev-cli/dev.jsonc` | ci-tool | examined | read in full |
| `.config/dotnet-tools.json` | ci-tool | examined | in no boundary of `scope.md`; read for RR-ci-tool-05 |
| `.tools/timewarp/ganda/audit/` | ci-tool | skipped | two generated baselines, not part of this boundary |
| Green-key tests | ci-tool | sampled | about half of `green-key-01-rules.cs`, and searches |
| CI history on GitHub | ci-tool | sampled | run and artifact lists from 2026-11-28; logs of 13 runs |
| Green-key code in ganda, architecture, dev-tools-app | ci-tool | sampled | ganda's skip planner by search; file lists of the others |
| CI behavior on Windows and macOS runners | ci-tool | unverified | CI uses Linux only |
| `tests/ci-tests/`, `tests/ci-standalone/`, `tests/scripts/`, `tests/Directory.Build.props` | surface | examined | read, except part of `test-mcp-server.cs` |
| Other tests | surface | sampled | scripts over all files; parts of eight files read |
| `samples/` | surface | sampled | all readmes, the example list, shared props and about 12 source files |
| `skills/` | surface | sampled | `tw-nuru` and `tw-nuru-verify` in full; parts of the other two |
| `readme.md`, `glossary.md`, getting started, performance page | surface | examined | read and compared with the code or results |
| Other documentation | surface | sampled | link and snippet scripts over all pages; about 10 pages read in part |
| `benchmarks/` | surface | sampled | file list, two result files, one app and one script |
| `spikes/`, `.agent/` | surface | sampled | file lists, the spike's readme and the agent instructions |
| `changelog.md`, entries of tasks 644 to 647 | surface | examined | added by the drift; compared with the code, and their links resolve |
| `changelog.md`, the rest | surface | sampled | first entries only |
| Community feedback, posts and presentations | surface | skipped | history, not a description of the product |
| `.gitignore` | none | sampled | in no boundary of `scope.md`; the one line added by the drift was read |
| Files behind RR-x-01 to RR-x-07 | synthesis | sampled | read or searched only to check cross-boundary claims; no area above changes status |
