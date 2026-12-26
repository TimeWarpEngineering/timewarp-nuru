# Inventory

Paths are relative to the source checkout named in `scope.md`. Read on 2026-12-23 at the reviewed
revision `6459de92a`. The checkout's `HEAD` was `61681cec1`; the only difference between the two is
`task.md` in the excluded host folder. `git status --porcelain` was empty, so no finding rests on an
uncommitted file.

Method: manifests, `#:project` and `#:package` lines, and `Purpose` and `Design` regions were read.
Type lists and reference counts come from `git grep`. No build, restore, or test was run. This file
lists leads, not findings. A reviewer must check each lead before using it.

## Projects

All target `net11.0` (`Directory.Build.props:18`) at version `4.0.0-beta.30`
(`source/Directory.Build.props:17`). Projects under `source/` are packable unless they opt out
(`source/Directory.Build.props:27`).

| Project | Ships as | Responsibility | `.cs` files / lines |
|---------|----------|----------------|---------------------|
| `source/timewarp-nuru/` | `TimeWarp.Nuru` | Runtime: builder DSL, app state, invocation, DI scopes, capabilities, telemetry, REPL, completion, converters. The package also carries the analyzer DLL and the JSON context task | 132 / 13,943 |
| `source/timewarp-nuru-analyzers/` | `TimeWarp.Nuru.Analyzers`, and inside `TimeWarp.Nuru` | Source generator (one, `NuruGenerator`), model validation, NURU diagnostics | 195 / 31,705 |
| `source/timewarp-nuru-parsing/` | Not packed (`timewarp-nuru-parsing.csproj:7`) | Route pattern grammar. Its source is compiled into the two projects above | 36 / 3,096 |
| `source/timewarp-nuru-build/` | Not packed alone (`timewarp-nuru-build.csproj:23`); its output is packed in `TimeWarp.Nuru` | MSBuild task that writes the JSON serializer contexts before compile, reusing the generator's extractors | 4 / 700 |
| `source/timewarp-nuru-daemon/` | `TimeWarp.Nuru.Daemon` | Serve an app over a per-user Unix socket, and the forwarding client | 10 / 1,490 |
| `source/timewarp-nuru-mcphost/` | `TimeWarp.Nuru.McpHost` | Expose an app's routes as MCP tools | 10 / 1,088 |
| `source/timewarp-nuru-search/` | `TimeWarp.Nuru.Search`, a tool named `nuru` | Index and search the capabilities of Nuru CLIs in SQLite FTS | 14 / 1,340 |
| `source/timewarp-nuru-devcli/` | `TimeWarp.Nuru.DevCli`, source only | Shared dev CLI endpoints and services that consumers compile | 69 / 8,820 |
| `source/timewarp-nuru-mcp/` | Not packed unless `NuruMcpPack=true` (`timewarp-nuru-mcp.csproj:17-18`) | Frozen documentation MCP server | 14 / 2,177 |

Six packages ship by default: `TimeWarp.Nuru`, `.Analyzers`, `.Daemon`, `.McpHost`, `.Search`,
`.DevCli`.

The solution (`timewarp-nuru.slnx`) lists only the nine source projects. The dev CLI, tests, samples,
benchmarks, and spikes are built as runfiles or as separate projects outside it.

### Outside `source/`

| Area | Content |
|------|---------|
| `tools/dev-cli/` | This repo's dev CLI, 30 files and 5,351 lines. It compiles the DevCli content by path (`Directory.Build.props:61-75`) and adds pipeline stages and the green-key ledger |
| `tools/nuru-key-bindings/` | Small key binding tool, 2 files |
| `runfiles/` | `generate-internals-visible-to.cs`, `aot-benchmark.cs` |
| `samples/` | Fluent 23, endpoints 223, hybrid 4, editions 11, and aspire 2 `.cs` files |
| `benchmarks/` | Nine competitor CLI projects plus `bench-nuru`, dispatch, startup, telemetry, and BenchmarkDotNet |
| `spikes/roslynk-cli/` | 14 `.cs` files. Needs an external project through `RoslynkProject` |
| `skills/` | `tw-nuru`, `tw-nuru-verify` (16 probes and a consumer check script), a System.CommandLine migration guide, `tw-cli-search` |

The repo has no non-.NET manifest (`package.json`, `go.mod`, or similar).

## Public API surface

Route DSL and attributes, plus these groups of public types in `TimeWarp.Nuru`:

- **App and builder:** `NuruApp`, `NuruAppBuilder`, `EndpointBuilder<TBuilder>`, `GroupBuilder<TParent>`,
  `CompiledRouteBuilder`, and nested variants.
- **Attributes:** `NuruRoute`, `NuruRouteGroup`, `NuruRouteAlias`, `NuruRouteExample`, `Parameter`,
  `Option`, `GroupOption`, `Exclusive`, `LocalOnly`, `NuruCliBinding`, `NuruEndpointAssembly`,
  `ConfigurationKey`.
- **Invocation:** `NuruInvocation`, `NuruCallContext`, `NuruCallTerminal`, `NuruBindError`,
  `NuruForwarding`, `INuruRouteForwarder`, leases and session caches.
- **Behaviors, telemetry, conversion, capabilities:** `INuruBehavior`, `BehaviorContext`,
  `NuruTelemetryOptions`, `IRouteTypeConverter`, `CapabilitiesResponse` and its parts.
- **REPL and completion:** `ReplSession`, `ReplConsoleReader`, key binding profiles and builders,
  `CompletionSourceRegistry`, shell script generation.
- **Parsing:** `PatternParser`, `CompiledRoute`, `RouteMatcher` and three subclasses, `ParseError` and
  `SemanticError` records. They reach consumers through the source include.

Members that exist only for generated code are public and marked `EditorBrowsable.Never`
(`source/timewarp-nuru/nuru-app.cs`, Design region).

`TimeWarp.Nuru.Daemon` adds `AddServeRoute`, `NuruDaemonServer`, `NuruDaemonClient`,
`NuruDaemonOptions`, and `NuruDaemonPaths`. `TimeWarp.Nuru.McpHost` adds `AddMcpRoute`,
`NuruMcpServer`, `NuruMcpToolCatalog`, `NuruMcpToolInvoker`, and `WithNuruTools`. The repo has no HTTP
endpoint.

CLI routes: `nuru` (search, index list, index rebuild, index clear), the DevCli endpoints (`clean`,
`self-install`, `check-version`, `release`, `audit`, `doctor`, `benchmark list`, `benchmark run`, and
opt-in `test`), and this repo's `build`, `format`, `analyze`, `verify-samples`, and `workflow`.

## Templates and generated output

| Producer | Output | Where to read it |
|----------|--------|------------------|
| `NuruGenerator` and 51 emitter files | `NuruGenerated.g.cs`: interceptors, matcher, binder, help, completion, REPL provider, capabilities | `artifacts/generated/dev.cs/TimeWarp.Nuru.Analyzers/TimeWarp.Nuru.Generators.NuruGenerator/NuruGenerated.g.cs`, 10,524 lines, dated 2026-12-22, for this repo's dev CLI. It is ignored by git and may predate the snapshot |
| `GenerateNuruJsonContextTask` | `NuruUserTypesJsonContext.g.cs` | Under a consumer's `obj/`. Not sampled in this unit |
| `runfiles/generate-internals-visible-to.cs` | `internals-visible-to.g.cs`, committed three times with one identical blob: `timewarp-nuru`, `timewarp-nuru-parsing`, `timewarp-nuru-mcp` | In the tree |
| `DynamicCompletionScriptGenerator` | bash, zsh, fish, and PowerShell scripts | Templates in `source/timewarp-nuru/completion/completion/templates/` |
| `TimeWarp.Nuru.DevCli` content | C# compiled by the consumer | `source/timewarp-nuru-devcli/content/any/`, included by `build/TimeWarp.Nuru.DevCli.props` |

Only the outline and first 70 lines of the emitted dev CLI file were read here. The `emit` reviewer
must read it, and must cover paths the dev CLI does not use (daemon, MCP, REPL) from the emitters and
the cases in `generator-75-consumer-surface-no-ivt.cs`.

## Tests

| Location | `.cs` files | Covers |
|----------|-------------|--------|
| `tests/timewarp-nuru-tests/generator/` | 79 | Generator, diagnostics, consumer compile |
| `tests/timewarp-nuru-tests/repl/`, `completion/` | 57, 8 | REPL, key bindings, completion |
| `tests/timewarp-nuru-tests/routing/`, `parser/`, `lexer/` | 50, 20, 17 | Matching and grammar |
| `tests/timewarp-nuru-tests/devcli/` | 46 | DevCli services, green key, package layout |
| Other folders in `tests/timewarp-nuru-tests/` | 48 | Help, capabilities, auto tests, telemetry, conversion, options, configuration, builder, group options |
| `tests/timewarp-nuru-daemon-tests/`, `-mcphost-tests/`, `-search-tests/`, `-mcp-tests/` | 6, 9, 7, 8 | The host projects |
| `tests/devcli-consumer-check/` | 2 | Compiles DevCli content as a consumer does |

Two phases run them: one assembly for most files (`tests/ci-tests/`), and standalone runs for files
that cannot share it (`tests/ci-standalone/`). The main reason for the second phase is that the
analyzers library and `TimeWarp.Nuru` both define the parsing types (CS0433). No test results were
checked in this unit.

## Leads for boundary reviewers

Each was seen in the tree. None has been traced to an impact.

| Lead | Evidence | Boundary |
|------|----------|----------|
| 22 of 27 locator classes have no reference outside their own file | `git grep -w` over `source/` and `tests/`. Referenced: `AddConfigurationLocator`, `BuildLocator`, `CreateBuilderLocator`, `ReferencedEndpointLocator`, `RunAsyncLocator` | `gen-model` |
| Public types whose own Open Questions say nothing uses them | `source/timewarp-nuru/endpoints/execution-strategy.cs:11`, `source/timewarp-nuru/SuppressNuruInvokerGenerationAttribute.cs:14` | `core` |
| 17 source files carry an unanswered Open Questions region | `git grep '#region Open Questions' -- source` | `core`, `repl`, `parsing`, `hosts`, `package` |
| Friend grants to assemblies with no project here | `timewarp-nuru.csproj:23` (`TimeWarp.Nuru.Repl`), `timewarp-nuru-parsing.csproj:12` (`TimeWarp.Nuru.SourceGen.Sandbox`), `source/timewarp-nuru-mcp/global-usings.cs:26` (`mcp-06-server-integration`) | `package` |
| The friend grant generator writes to three folders that no longer exist, and newer tests are missing from its output | `runfiles/generate-internals-visible-to.cs`, `outputFiles`; for example `doctor-01-runner` and `parser-20-raw-catchall` have no grant | `package` |
| A compiler-visible property no generator reads, and an exclude for a folder that does not exist | `Directory.Build.props:45` (`UseNewGen`), `timewarp-nuru-analyzers.csproj:63` (`reference-only`) | `package` |
| The analyzer packs `Microsoft.Extensions.Logging.Abstractions`, but logging in the parsing source is compiled out for it | `timewarp-nuru-analyzers.csproj:18,39,69`; `parsing/pattern-parser.cs:8-9`; CS8785 is suppressed in `timewarp-nuru.csproj:10` and `tests/Directory.Build.props:17` | `package` |
| Two near-copies of `ConsoleRedirect` | `source/timewarp-nuru-daemon/console-redirect.cs`, `source/timewarp-nuru-mcphost/console-redirect.cs` | `hosts` |
| A default kept in step by comment | `an/generators/interpreter/dsl-interpreter.cs:28` against `NuruDaemonOptions.DefaultIdleTimeout` | `extract` |
| Hand-kept lists: 53 test excludes, 57 DevCli source includes, and the package layout list | `tests/ci-tests/Directory.Build.props:63-188,226-286`; `nupkg-layout-check.cs`. Only the layout list has a parity test | `surface`, `devcli` |
| A readme calls the parsing project a source-only NuGet package, but it is not packable | `source/timewarp-nuru-parsing/readme.md` against `timewarp-nuru-parsing.csproj:7` | `surface` |

## Not checked here

- Which org repos use each package, and which DevCli endpoints they call. A deletion finding on
  public API needs that check.
- Correctness of any code path. That is the boundary reviewers' work.

Status: complete
