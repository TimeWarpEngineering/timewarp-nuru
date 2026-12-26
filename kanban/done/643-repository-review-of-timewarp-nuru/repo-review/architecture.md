# Architecture: observed and intended

Read at revision `6459de92a`. This file is frozen with the inventory checkpoint. The proposed diagram
belongs to `proposed-architecture.md`.

Short names: `nuru` is `source/timewarp-nuru/timewarp-nuru.csproj`; `analyzers`, `parsing`, `build`,
`daemon`, `mcphost`, `search`, `devcli`, and `mcp` are the other projects under `source/`. An edge
"E7" is the row with that number in the edge table.

## Observed diagram

```mermaid
flowchart TD
  subgraph shipped[Shipped packages]
    nuru[TimeWarp.Nuru]
    analyzers[TimeWarp.Nuru.Analyzers]
    daemon[TimeWarp.Nuru.Daemon]
    mcphost[TimeWarp.Nuru.McpHost]
    search[TimeWarp.Nuru.Search]
    devcli[TimeWarp.Nuru.DevCli, source only]
  end
  subgraph internal[Not packed alone]
    parsing[parsing source]
    build[JSON context build task]
    mcp[Nuru.Mcp, frozen]
    devtool[tools/dev-cli]
  end
  subgraph siblings[Sibling packages]
    terminal[TimeWarp.Terminal]
    builder[TimeWarp.Builder]
    amuru[TimeWarp.Amuru]
    amurutools[TimeWarp.Amuru.Tools]
    contracts[TimeWarp.Contracts]
    mediator[TimeWarp.Mediator]
    mediatorgen[TimeWarp.Mediator.Generators]
  end

  nuru -->|analyzer, packed inside| analyzers
  nuru -->|build order, packed inside| build
  nuru -->|compiles source| parsing
  analyzers -->|compiles source| parsing
  build -->|library reference and friend access| analyzers
  daemon --> nuru
  mcphost --> nuru
  mcp --> nuru
  search --> nuru
  search -->|analyzer| analyzers
  search -->|build order| build
  devtool --> nuru
  devtool -->|analyzer| analyzers
  devtool -->|compiles source| devcli
  analyzers -.->|emits type names| nuru
  analyzers -.->|emits type names| daemon
  analyzers -.->|emits type names| mcphost

  nuru --> terminal
  nuru --> builder
  nuru --> amuru
  nuru --> contracts
  nuru --> mediator
  nuru --> mediatorgen
  analyzers -->|private| contracts
  search --> amuru
  search --> terminal
  devtool --> amuru
  devtool --> amurutools
  devcli -.->|needs, not declared| amurutools
  devcli -.->|needs, not declared| nuru
```

A solid line is a reference or source include in a manifest. A dotted line is a dependency that no
manifest states.

## Edges

### Between projects

| # | From | To | Kind | Source |
|---|------|----|------|--------|
| E1 | nuru | analyzers | Analyzer `ProjectReference`; DLL packed in `analyzers/dotnet/cs` | `timewarp-nuru.csproj:77-81`, `:118` |
| E2 | nuru | build | Build-order `ProjectReference`; output packed in `build/net11.0` | `timewarp-nuru.csproj:84-88`, `:153-163` |
| E3 | nuru | parsing | `Compile Include` of all parsing source | `timewarp-nuru.csproj:93` |
| E4 | analyzers | parsing | `Compile Include` of all parsing source, with `ANALYZER_BUILD` | `timewarp-nuru-analyzers.csproj:58`, `:18` |
| E5 | build | analyzers | Library `ProjectReference` | `timewarp-nuru-build.csproj:38-40` |
| E6 | daemon | nuru | `ProjectReference` | `timewarp-nuru-daemon.csproj:23` |
| E7 | mcphost | nuru | `ProjectReference` | `timewarp-nuru-mcphost.csproj:27` |
| E8 | mcp | nuru | `ProjectReference` | `timewarp-nuru-mcp.csproj:44` |
| E9 | search | nuru | `ProjectReference` | `timewarp-nuru-search.csproj:45` |
| E10 | search | analyzers | Analyzer `ProjectReference` | `timewarp-nuru-search.csproj:46-49` |
| E11 | search | build | Build-order `ProjectReference`, and an import of the task's targets | `timewarp-nuru-search.csproj:50-53`, `:41-42` |
| E12 | tools/dev-cli | nuru, devcli, analyzers | `ProjectReference`; the analyzer as an analyzer | `tools/dev-cli/Directory.Build.props:80-86` |
| E13 | tools/dev-cli | devcli | `Compile Include` of content by path | `tools/dev-cli/Directory.Build.props:61-75` |
| E14 | mcp | samples | Embeds `fluent-syntax-examples.cs` | `timewarp-nuru-mcp.csproj:48` |

### Tests, samples, benchmarks, and spikes

| # | From | To | Source |
|---|------|----|--------|
| E15 | All tests | nuru, analyzers (as analyzer), Jaribu | `tests/Directory.Build.props:41-47` |
| E16 | `tests/ci-tests` | nuru, mcp, mcphost, daemon, search | `tests/ci-tests/Directory.Build.props:290-294` |
| E17 | `tests/ci-tests` | devcli content; one `tools/dev-cli` file | `tests/ci-tests/Directory.Build.props:226-286`, `:272` |
| E18 | 43 generator tests | analyzers, as a library | `#:project` lines; for example `generator-75-consumer-surface-no-ivt.cs:5` |
| E19 | `generator-60` | build | `generator-60-json-context-referenced-endpoints.cs:3` |
| E20 | Host test runfiles | daemon, mcphost, search, mcp | `#:project` line 2 of each file in the four host test folders. `daemon-03` also uses mcphost; `mcphost-03`, `-05`, and `-06` also use daemon |
| E21 | `tests/devcli-consumer-check` | nuru, analyzers, Amuru, Amuru.Tools, and the devcli props | `devcli-consumer-check.csproj`; nuru at `:78`, analyzers at `:80` |
| E22 | All samples | analyzers (as analyzer) | `samples/Directory.Build.props:41-44` |
| E23 | Samples | nuru; mcphost in 3 runfiles; daemon in 1 | `#:project` lines; `samples/endpoints/16-daemon/served-app.cs:27-28` |
| E24 | Benchmarks, spikes, `tools/nuru-key-bindings` | nuru, analyzers | For example `bench-nuru.csproj:6-8`, `spikes/roslynk-cli/Directory.Build.props:21` |

### Friend access

| # | Owner | Granted to | Source |
|---|-------|------------|--------|
| E25 | nuru | 374 test and benchmark names, `run-ci-tests`, `TimeWarp.Nuru.Repl` | `internals-visible-to.g.cs`, `internals-visible-to.cs:5`, `timewarp-nuru.csproj:23` |
| E26 | parsing | The same 374 names, and `TimeWarp.Nuru.SourceGen.Sandbox` | `internals-visible-to.g.cs`, `timewarp-nuru-parsing.csproj:12` |
| E27 | analyzers | `TimeWarp.Nuru.Build`; the 374 names also arrive through E4, which compiles the parsing project's copy | `timewarp-nuru-analyzers/global-usings.cs:36`, `timewarp-nuru-analyzers.csproj:58` |
| E28 | mcp | The same 374 names, and six more | `internals-visible-to.g.cs`, `global-usings.cs:21-26` |
| E29 | search | Seven test names and `run-ci-tests`; one of the seven, `timewarp-nuru-search-tests`, is a folder name | `timewarp-nuru-search/global-usings.cs:26-33` |

E3 gives `nuru` the same 374 grants a second time.

### To sibling packages, and packages in public signatures

| # | From | Package | Source | Seen in a public signature |
|---|------|---------|--------|----------------------------|
| E30 | nuru | TimeWarp.Terminal | `timewarp-nuru.csproj:33` | `NuruApp(ITerminal?)`, `nuru-app.cs:145` |
| E31 | nuru | TimeWarp.Builder | `timewarp-nuru.csproj:34` | `CompiledRouteBuilder : IBuilder<CompiledRoute>`, `compiled-route-builder.cs:26` |
| E32 | nuru | TimeWarp.Amuru | `timewarp-nuru.csproj:56` | No. Used by `repl-console-reader.clipboard.cs` only |
| E33 | nuru | TimeWarp.Contracts | `timewarp-nuru.csproj:64` | `NuruProblems` returns `SharedProblemDetails`, `nuru-problems.cs:34` |
| E34 | nuru | TimeWarp.Mediator, TimeWarp.Mediator.Generators | `timewarp-nuru.csproj:65-66` | Named in emitted code; no use in the runtime source |
| E35 | nuru | Microsoft.Extensions.Configuration, Logging | `timewarp-nuru.csproj:39`, `:45` | `ConfigureServices(Action<IServiceCollection, IConfiguration?>)`, `nuru-app-builder.configuration.cs:54`; `ILoggerFactory`, `nuru-app.cs:71` |
| E36 | nuru | OpenTelemetry and its OTLP exporter | `timewarp-nuru.csproj:52-53` | `TracerProvider`, `nuru-app.cs:141`; `OtlpExportProtocol`, `nuru-otlp-endpoint.cs:57` |
| E37 | analyzers | TimeWarp.Contracts, private | `timewarp-nuru-analyzers.csproj:45-47` | No |
| E38 | mcphost | ModelContextProtocol | `timewarp-nuru-mcphost.csproj:23` | `NuruMcpTool : McpServerTool`, `nuru-mcp-tool.cs:13` |
| E39 | search | TimeWarp.Amuru, TimeWarp.Terminal | `timewarp-nuru-search.csproj:32-33` | Tool, not a library |
| E40 | tools/dev-cli | TimeWarp.Amuru, TimeWarp.Amuru.Tools | `tools/dev-cli/Directory.Build.props:91-92` | Tool, not a library |
| E41 | tests | TimeWarp.Jaribu; Amuru and Amuru.Tools in some runfiles | `tests/Directory.Build.props:41`; `#:package` lines | Not shipped |

Repo-wide build-only references are `TimeWarp.Build.Tasks` and `TimeWarp.SourceGenerators`
(`Directory.Build.props:92,97`). `nuru` clears `PrivateAssets` on `TimeWarp.Build.Tasks` so that it
flows to consumers (`timewarp-nuru.csproj:28`).

### Dependencies no manifest states

| # | From | To | Evidence |
|---|------|----|----------|
| E42 | analyzers | nuru public members | Emitters write `global::TimeWarp.Nuru.*` names as strings, for example `NuruForwarding.TryForwardAsync` and `NuruCommandLease.Enter` |
| E43 | analyzers | daemon public members | `interceptor-emitter.builtin-routes.cs:134-138`, `interceptor-emitter.cs:136,246,325` |
| E44 | analyzers | mcphost public members | `interceptor-emitter.builtin-routes.cs:118-124` |
| E45 | devcli content | nuru, Terminal, Mediator, Amuru, Amuru.Tools | The content calls `Shell.Builder`, `Git.FindRoot`, `DotNet.*`, and `Gh.*`. The project sets `SuppressDependenciesWhenPacking` (`timewarp-nuru-devcli.csproj:15`), so the package declares none of them. Consumers add them, as `devcli-consumer-check.csproj` does |

## Checks on the observed edges

- **Cycles between projects:** none among E1 to E13. `build -> analyzers` and `nuru -> build` do not
  close a loop, because `analyzers` references no project here. Counting E42, `nuru` and `analyzers`
  depend on each other: one packs the generator, and the generator names the other's members. That is
  normal for a generator, and no type system checks it.
- **Transitive leaks from compiled packages:** none found. Each package in E30 to E38 that appears in
  a public signature is a normal dependency of the package that exposes it. The scan was a `git grep`
  over single-line public declarations, so a type on a wrapped line could be missed. The `core` and
  `hosts` reviewers should confirm.
- **Undeclared needs:** E45 is the one case. It is recorded as a lead for `package` and `devcli`. The
  package is source only, and whether the missing declaration is intended has no intent source beyond
  the comment "This is a source-only package".
- **One type in two assemblies:** E3 and E4 define the parsing types in both `TimeWarp.Nuru` and
  `TimeWarp.Nuru.Analyzers`. Any compilation that references both as libraries fails with CS0433. That
  forces most standalone test runs (E18, `tests/ci-tests/Directory.Build.props:54-56`).
- **Analyzer shipped twice:** `TimeWarp.Nuru` carries `TimeWarp.Nuru.Analyzers.dll` (E1), and the same
  DLL ships as its own package. What happens when one consumer references both was not checked.

## Intended constraints

Each rule comes from code, an enforced check, or a Design region.

| # | Rule | Intent source | Machine check today |
|---|------|---------------|---------------------|
| C1 | Generated code names only public members of `TimeWarp.Nuru`, `.Daemon`, and `.McpHost`, plus what the consumer or the build task declares | `an/generators/nuru-generator.cs:16-25` | Existing: `generator-75-consumer-surface-no-ivt` compiles emitter output under a name with no friend grant. New emitter paths need a case added by hand |
| C2 | The runtime and the generator parse route patterns with one grammar | `parsing/pattern-parser.cs:6-7` | Existing: both compile the same source (E3, E4) |
| C3 | The analyzer must not depend on logging | `parsing/pattern-parser.cs:8-9` | Partly: `ANALYZER_BUILD` removes the code. Proposed: a check that the analyzer references and packs no logging assembly |
| C4 | Core knows only the forwarding contract and does not reference the daemon package | `source/timewarp-nuru/invocation/nuru-route-forwarding.cs:6` | None beyond the current absence of the edge. Proposed: `PackageConformance.Check` on `nuru -> daemon` |
| C5 | Library projects that own no mediator handlers do not run the Mediator generator | `source/Directory.Build.targets:9-39`, task 566 | Existing: the target removes the analyzer item when `NuruLibraryNoMediatorGenerator` is set. Setting it is by hand in three projects |
| C6 | Source projects do not import the JSON context targets, to avoid a bootstrap loop | `source/Directory.Build.targets:5-6`, `Directory.Build.targets:5-7` | None. `search` imports them (E11). The comment's reason is that `build` cannot load itself, and `search` is downstream of `build`, so whether this is an exception or stale wording is a question for `package` |
| C7 | Files packed under `build/` and `analyzers/` are named one by one and match the layout gate | `timewarp-nuru.csproj:142-152`, `nupkg-layout-check.cs:10-15` | Existing: `nupkg-layout-02-csproj-gate-parity` and the package gate in `dev workflow` |
| C8 | The JSON context task reuses the generator's extractors, so both see the same types | `GenerateNuruJsonContextTask.cs:8-11` | Existing: E5 makes it structural |
| C9 | DevCli content compiles under a consumer's settings | `tests/devcli-consumer-check/devcli-consumer-check.csproj` | Existing: the CI samples stage builds it |
| C10 | The daemon idle timeout default is the same in the generator and in `NuruDaemonOptions` | `an/generators/interpreter/dsl-interpreter.cs:28` | None found. Both are 10 minutes today (`dsl-interpreter.cs:154`, `nuru-daemon-options.cs:21`). Proposed: a test that compares them |
| C11 | CsCheck is for tests only | `Directory.Packages.props:43` | None. No product project references it today |
| C12 | Code uses `ITerminal` and Amuru, not `System.Console` or `ProcessStartInfo` | `BannedSymbols.txt` | Existing: BannedApiAnalyzers, on every project that imports the root props |

No observed edge breaks a rule in this table. C6 is an open question, not a Violation.

`ganda repo audit --list-checks` has no dependency-direction check on 2026-12-23, and the repo has no
`PackageConformance` test. Every rule on edge direction rests on the edge being absent.

## Evidence gaps

| Question | Sources checked | Where the rule would live |
|----------|-----------------|---------------------------|
| May `daemon` and `mcphost` reference each other? They do not today | Both project files, and Design regions in both projects | A Design region in each project, and a `PackageConformance` test |
| May the generator name types from optional packages (E43, E44), or should those packages supply the call themselves? C1 permits it but does not say why | `nuru-generator.cs`, `app-model.cs`, `nuru-route-forwarding.cs` | Design region in `interceptor-emitter.builtin-routes.cs` |
| Who is `TimeWarp.Nuru.Analyzers` for as a separate package? | Its project file; `TimeWarp.Nuru` already carries the DLL | A comment or Design note in `timewarp-nuru-analyzers.csproj` |
| Which packages must a DevCli consumer reference, and at what versions? | `timewarp-nuru-devcli.csproj`, its props, and the consumer check | The nuspec dependencies, or a check in the props file |
| Should OpenTelemetry, Mediator, and Amuru be required by every app that uses `TimeWarp.Nuru`? | `timewarp-nuru.csproj:31-67`. Its comments explain how each flows, not why it is required | Design region on the project or on the telemetry emitter |

## Documentation compared

Only two documents were compared here. The rest belongs to `surface`.

- `source/timewarp-nuru-parsing/readme.md` says the parsing code ships as a source-only package. The
  project is not packable (`timewarp-nuru-parsing.csproj:7`). This looks like drift.
- `.agent/local/nuru-specific.md` lists `timewarp-nuru-core` as the core library and
  `tests/timewarp-nuru-core-tests/` as its tests. Neither folder exists; the code is in
  `source/timewarp-nuru/` and the tests are in `tests/timewarp-nuru-tests/`. This looks like drift.

Status: complete
