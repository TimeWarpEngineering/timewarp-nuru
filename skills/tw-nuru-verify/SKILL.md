---
name: tw-nuru-verify
description: Verify a shipped TimeWarp.Nuru release the way a consumer uses it - restore the package and the nuru CLI from a clean cache, drive the shipped public builder API, run the packaged DevCli against its vendor config, audit the global NuGet cache, report which docs are out of date with the source, and write evidence a PR or release note can quote. Use after publishing a Nuru release, before promoting a beta, when docs or builder APIs changed, or when asked to "verify the release", "check Nuru as a consumer", or "run the consumer check".
---

# Nuru consumer verification

Repo tests build against project references, with this repo's `Directory.Build.props`. A consumer
gets none of that. They run `dotnet add package TimeWarp.Nuru` and copy a snippet from the README.
This skill does the same thing and records what happened.
(why: task 523, Steven approved the consumer-use check 2026-10-23)
(why: Steven 2026-10-23 docs are not the source of truth)
(why: task 527 2026-10-25, logging probes follow the removal of UseLogging/UseConsoleLogging)
(why: task 613 2026-12-09, 551, 552, 585 and 586 shipped past this check; telemetry cases and the
generated-code docs rule close those gaps)
(why: task 635 2026-12-19, the vendor dev.jsonc path of 632/633 had source and compile coverage
only; the devcli step runs the packaged DevCli)

## The source is the authority

The source code, with the `#region Purpose` and `#region Design` blocks in each file, defines what
Nuru is meant to do. The docs and the README do not. So:

- Probe coverage comes from the **shipped public API** (public builder and extension methods in
  `source/`, as compiled into the package), plus Purpose/Design regions where they exist.
- A doc snippet that fails to build is a **doc defect**: the docs are out of date with the source.
  It is reported in its own section and does not fail the release verdict.
- The exception: when the source public API says the snippet should work, the failure is a
  **code defect**. The probe for that API shows it and fails the verdict. Example on
  4.0.0-beta.5: `AddCheckUpdatesRoute()` is public in source but the package gives `CS0122`;
  `UseLogging` and `UseConsoleLogging` were public in source but the generator answered
  `NURU_S999`. Task 527 removed them from the public API, so their probes went with them.

It exists because of three failures that got past tests, the REPL and `--capabilities`. Rows below
the first three are failures that later shipped past this check too, and the change that closes
each gap:

| Failure | Class | What catches it here |
|---------|-------|----------------------|
| nuru#242 | Builder configure APIs advertised as live were stubs | **probes**: one app per shipped public API, run with an expected effect |
| nuru#296 | Living docs taught pre-3.0 APIs | **docs**: every snippet that builds an app is compiled against the package and reported as a doc defect |
| state#647 | A local pack poisoned the global NuGet cache under the release version | **cache**: every restored package is compared with the global cache entry |
| nuru#552 | `UseTelemetry()` alone exported no command spans; the telemetry probe added `TelemetryBehavior` itself and hid it | **probes**: the telemetry probe calls `UseTelemetry()` only, with metrics and logs off, and the case expects `command.name` in the export |
| nuru#551 | OTLP `http/protobuf` posted every signal to the base endpoint (`POST /`), not `/v1/traces` | **probes**: an `otlp` case with `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf` expects `POST /v1/traces` in the capture |
| nuru#585, nuru#586 | An anonymous-type return and `{name:string}` made the generator emit code that does not compile; the docs step called both snippets `fragment` | **docs**: a snippet whose only errors are in generator output (`*.g.cs`) is `broken` |
| nuru#469, nuru#470 | DevCli moved its config to `.tools/timewarp/dev-cli/dev.jsonc`. Repo tests covered the locator from source and CI compiled the content, but nothing ran the packaged DevCli | **devcli**: a consumer built from the package runs `check-version` in a repo that holds only the vendor file, and the file's value must reach the command |

## Run it

```bash
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh                         # latest on nuget.org
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.5  # a given release
```

A candidate that is not published yet runs from a local feed. Build it under a unique prerelease
version that nuget.org does not have. `dotnet build` packs (`GeneratePackageOnBuild`); `dotnet pack`
in Release can repack stale binaries (task 528). Then point the check at the feed. The docs tag
does not exist yet, so leave docs out or pass `--docs-ref HEAD`:

```bash
dotnet build source/timewarp-nuru/timewarp-nuru.csproj -c Release -p:Version=4.0.0-t635.1 -p:PackageOutputPath=/tmp/candidate-feed/
dotnet build source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj -c Release -p:Version=4.0.0-t635.1 -p:PackageOutputPath=/tmp/candidate-feed/
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --source /tmp/candidate-feed --version 4.0.0-t635.1 --steps cache,devcli
```

Add `-p:Version`/`-p:PackageOutputPath` builds of `timewarp-nuru-search` for `--steps cli`.

Run it from a timewarp-nuru checkout with tags fetched (`git fetch --tags`). The docs step reads
the docs at tag `v<version>`, which are the docs a consumer of that version reads. The full run
takes about 90 seconds after the first restore.

| Option | Use |
|--------|-----|
| `--steps cache,probes,cli,devcli,docs` | Run a subset (launch always runs). All five by default |
| `--docs-strict` | Doc defects fail the run. Use for doc-changing tasks |
| `--docs readme` | Only the README snippets |
| `--docs-ref HEAD` | Check this branch's docs against the shipped package |
| `--source <feed> --version <v>` | A candidate in a local feed. The version must not exist on nuget.org. `TimeWarp.Nuru*` restores only from the feed; dependencies come from nuget.org (why: task 528 2026-10-24) |
| `--global-cache <dir>` | Audit a cache other than `$NUGET_PACKAGES` / `~/.nuget/packages` |
| `--keep` | Keep the scratch folder to rebuild a probe by hand |

Exit codes: `0` means launch, cache, probes, cli and devcli all ran and passed. Doc defects do not
change the exit code unless you pass `--docs-strict`, which makes them failing too. `1` means one
of those checks failed. `2` means doctor refused to run. No check is skipped: a check that cannot
run in this environment is a doctor refusal. The one result that is neither pass nor fail is a
devcli `N/A`: the release's DevCli predates the vendor config path (4.0.0-beta.25 and older), so
there is nothing to smoke. It does not change the exit code, and the summary says `N/A`.

## What it does

**Doctor.** Before it runs, it refuses (exit 2) when:

- a `Directory.Build.*` or `Directory.Packages.props` sits above the scratch folder. MSBuild would
  import it and turn the consumer build into a repo build. A stale `/tmp/Directory.Build.props` from
  an agent session has done this before. Move the file or set `NURU_VERIFY_WORK`.
- `--source` is a local feed and the version is already on nuget.org. That is the state#647
  pattern. Pack candidates under a unique prerelease version instead.
- the version is not on nuget.org, or the docs tag is missing.
- a selected check cannot run: `script(1)` is missing for the REPL (pty) cases, `nc` is missing
  for the telemetry (otlp) case, `cli` is selected without `probes` (it searches the
  core-routing probe app), or `devcli` has no `git` or no checkout to read the
  TimeWarp.Amuru pins from.

**Launch.** It creates a scratch folder under `~/.cache/nuru-verify/` with its own `nuget.config`
(`<clear/>` plus one source), `NUGET_PACKAGES` and HTTP cache. Then it runs `dotnet new console`
and `dotnet add package TimeWarp.Nuru --version <v>`, and records which source the package came
from. Nothing in the run writes to the global cache.

**Drive.**

- *cache*: compares the content hash of every package in the private cache (TimeWarp.Nuru and its
  whole dependency graph) with the global cache entry for the same id and version. A mismatch is
  reported as `POISONED`, with the global entry's source and the folder to delete.
- *probes*: builds each `probes/*.cs` as its own consumer project, in one parallel solution build.
  Then it runs the cases in `probes/cases.tsv`. Modes: `run` (plain process), `pty` (`script(1)`
  types into the REPL with `-i`), `otlp` (`nc` listens on the probe's literal endpoint, the case's
  `env` is set on the app, and the capture must contain the expected text: the service name, a
  span attribute, or the HTTP request line).
- *cli*: `dotnet tool install TimeWarp.Nuru.Search` into the scratch folder, `nuru --version`, then
  `nuru index rebuild` and `nuru search` against the core-routing probe app.
- *devcli*: the packaged DevCli honors the vendor config when a consumer runs it. The consumer
  is a console project with `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` at the checked version,
  plus `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` (DevCli is source-only and declares no
  dependencies, so its readme has the consumer add them). Their versions are the pins in
  `Directory.Packages.props` at the docs ref, else in the checkout. `Program.cs` is the readme's
  Usage block. The step restores it into the private cache, then:
  - When the restored content does not name `.tools/timewarp/dev-cli/dev.jsonc`, the DevCli
    predates the vendor path: `N/A`, with the content's `dev.jsonc` references in
    `devcli/config-paths.txt`. A DevCli not published at that version is `N/A` too. A local
    candidate feed without DevCli is a `FAIL`.
  - Otherwise it builds the consumer and runs `check-version` in a fresh `git init` repo that
    holds only `.tools/timewarp/dev-cli/dev.jsonc` with
    `checkVersionConfig.feeds = "nuru-verify-vendor-sentinel"`. The pilot `.tools/devcli/dev.jsonc`
    and legacy `.timewarp/dev.jsonc` are absent (the case checks). An unknown feed name is a
    configuration error before any package lookup, so the run needs no network: exit 1 with
    `unknown feed(s): 'nuru-verify-vendor-sentinel'` and no `Warning:` (no conflict diagnostic).
  - A control run after deleting the file must take the defaults: exit 1 with
    `no packable projects found under source/` and no sentinel.
- *docs* scans Markdown in `readme.md`, `documentation/user/`, `documentation/developer/guides/`,
  `skills/` and `samples/`. Its report is separate from the release verdict. The `context` column
  in `snippets.tsv` shows how the check builds each C# block:
  - `program` builds a block containing `CreateBuilder` as an app.
  - `builder` supplies `var builder = NuruApp.CreateBuilder();` for a standalone
    `builder.Map("pattern", handler)` call so the old two-argument overload gets checked.
  - `endpoint` writes other blocks containing `[NuruRoute(` to `Endpoint.cs`, replacing
    `{ ... }` with `{ }` so route analysis runs. A two-line program discovers and runs endpoints.
  <!-- why: task 720 review M2, keep the report contexts in sync with the checker -->
  For program and builder blocks, the check also compares `dotnet run -- <args>` output with
  the following `# Output: <text>`. Each snippet gets one of three results:
  - `compiles`
  - `broken`: a Nuru API or package failure (DOC-DEFECT). `NURU_A001` always counts as broken. Examples: a `NuruAppBuilder` member
    that does not exist, `NURU_S999 Unrecognized DSL method`, a route the analyzer rejects, an
    inaccessible package type, or a call shape that no longer exists. `CS1501` (wrong argument
    count, such as `Map` with 2 arguments) is always broken. `CS1061` and `CS0117` (missing member)
    are broken unless the receiver is a host extension point such as `IServiceCollection` or
    `ILoggingBuilder`, where docs call their own or another package's extensions. `CS1061` (not
    `CS0117`) is also not blamed when the receiver is a C# built-in keyword type (`bool`, `byte`,
    `sbyte`, `char`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `nint`, `nuint`, `float`,
    `double`, `decimal`, `string`, optionally with `?` or `[]`): that is an assertion or helper
    library the reader adds, such as Shouldly's `ShouldBeTrue()` on `bool`. `object` and `dynamic`
    receivers stay blamed, and so does a missing member on a package type (`TestTerminal`,
    `ITerminal`, `NuruAppBuilder`).
    A snippet whose errors are all in generator output (`*.g.cs`) and none in its own code is
    broken too: it defines everything it uses, and the package emitted code that does not compile
    (nuru#585, nuru#586).
  - `fragment`: it only lacks names it never defined, such as its own handlers, services or types.
    Generator errors that follow from those missing names count as fragment too.

**Evidence.** By default it writes to `artifacts/nuru-verify/<version>/`:

```
summary.md                    DevCli vendor config smoke line (PASS, FAIL or N/A), release verdict
                              table (launch, cache, probes, cli, devcli), then a separate
                              "Docs out of date with source" section: DOC-DEFECT rows with file:line
environment.txt               version, source, docs ref, dotnet, scratch paths
launch/*.log                  dotnet new / dotnet add package transcripts
launch/timewarp.nuru.nupkg.metadata
cache/global-cache-audit.tsv  per package: match / POISONED / not-cached, both hashes
probes/build.log              the solution build
probes/NN-<probe>.log         per case: "$ command", stdout, stderr, exit code
probes/<probe>.build-errors.txt
cli/*.log
devcli/devcli-consumer.csproj, devcli/Program.cs, devcli/dev.jsonc   the consumer and the vendor file
devcli/restore.log, devcli/build.log
devcli/01-vendor.log          repo listing, then check-version with the vendor file
devcli/02-no-config.log       check-version without it (control)
devcli/config-paths.txt       N/A only: the dev.jsonc paths the release's DevCli names
docs/build.log, docs/snippets.tsv, docs/<snippet>.run.log
```

Every log has the command, stdout, stderr and the exit code. Paste `summary.md` into the PR or the
release notes.

**Cleanup.** It deletes the scratch folder unless you pass `--keep`. It does not change the global
cache. When the cache step reports `POISONED`, delete the folder it names, then restore again.

## Builder API coverage

Coverage comes from the shipped public API in `source/timewarp-nuru/`, not from the docs. Each
probe cites the source type and method it exercises. A public API without a probe is listed as
uncovered below, never silently omitted.

| Source API (file, type, method) | Probe | Observable effect |
|---------|-------|-------------------|
| `builders/nuru-app-builder/nuru-app-builder.routes.cs`, `NuruAppBuilder.Map`; `builders/endpoint-builder.cs`, `EndpointBuilder` `WithHandler`/`AsQuery`/`AsCommand`/`AsIdempotentCommand`/`Done`; typed, optional, option and catch-all parameters, exit codes | core-routing | output, exit code, `--capabilities` kind |
| `nuru-app-builder.cs`, `NuruAppBuilder.WithName`/`WithDescription`; built-in `--help`, `--version`, `--capabilities` | core-routing | text in output |
| `nuru-app-builder.routes.cs`, `NuruAppBuilder.WithGroupPrefix`; `builders/group-builder.cs`, `GroupBuilder.WithGroupPrefix` (nested) | group-prefix | grouped route runs |
| `nuru-app-builder.configuration.cs`, `NuruAppBuilder.ConfigureServices` | configure-services | injected service answers |
| `nuru-app-builder.configuration.cs`, `NuruAppBuilder.AddConfiguration` | add-configuration | env var reaches `IConfiguration` |
| `nuru-app-builder.cs`, `NuruAppBuilder.AddBehavior` | add-behavior | marker lines before and after the handler |
| `nuru-app-builder.routes.cs`, `NuruAppBuilder.AddTypeConverter` | type-converter | custom type binds |
| `completion/nuru-app-builder-extensions.cs`, `EnableCompletion` | enable-completion | `--generate-completion bash`, `__complete` |
| `nuru-app-builder.cs`, `NuruAppBuilder.ConfigureHelp` (row toggles, `ExcludePatterns`) | help-hide-rows, help-show-rows, help-exclude | `--help` changes with the options |
| `nuru-app-builder.routes.cs`, `NuruAppBuilder.Map<TEndpoint>()` with `[NuruRoute]` | endpoint-dsl | handler output |
| `nuru-app-builder.routes.cs`, `NuruAppBuilder.DiscoverEndpoints()` | discover-endpoints | two `[NuruRoute]` classes, no `Map<T>()`, both routes run |
| `nuru-app-builder.routes.cs`, `NuruAppBuilder.AddRepl(Action<ReplOptions>)` | repl | PTY session output |
| `nuru-app-builder.configuration.cs`, `NuruAppBuilder.UseTelemetry(Action<NuruTelemetryOptions>)`, with no explicit `TelemetryBehavior` | telemetry | service name and a command span (`command.name`) in the OTLP export; `POST /v1/traces` under `http/protobuf` |
| `nuru-app-builder.configuration.cs`, `NuruAppBuilder.ConfigureServices` with `AddLogging(b => b.AddConsole().SetMinimumLevel(...))`; endpoint handler and delegate handler `ILogger<T>` | add-logging | Information entry on the console, Debug entry filtered out |
| `nuru-app-builder-extensions.updates.cs`, `NuruAppBuilderExtensions.AddCheckUpdatesRoute` | add-check-updates-route | builds, route runs |

DevCli (the `devcli` step, not a probe): `TimeWarp.Nuru.DevCli`
`content/any/services/dev-cli-config-locator.cs`, `DevCliConfigLocator` (vendor path), read through
`RepoConfigService` by `content/any/endpoints/check-version-command.cs`, `CheckVersionCommand`
(`checkVersionConfig.feeds`, `PackageFeedsResolver`). Observable effect: the vendor file's feed
name in the error, and the defaults without the file. The other DevCli commands and the
`PullRequestBuildClassifier` reader are not run here. Their source-level coverage is
`tests/timewarp-nuru-tests/devcli/` (`dev-cli-config-01-discovery.cs`, `dev-cli-config-02-vendor-path.cs`),
and CI compiles the content as a consumer in `tests/devcli-consumer-check` (samples stage).

Uncovered public APIs (no probe yet):

| Source API | Why uncovered |
|------------|---------------|
| `nuru-app-builder.configuration.cs`, `NuruAppBuilder.UseTerminal(ITerminal)` | test-only API, covered by the repo's `TestTerminal` tests |
| `nuru-app-builder.configuration.cs`, `UseTelemetry()` (no options) | not yet probed |
| `nuru-app-builder.routes.cs`, `AddRepl()` (no options), `DiscoverEndpoints(params Type[])` | not yet probed |
| Public APIs in `timewarp-nuru-mcphost` and `timewarp-nuru-daemon` (`AddMcpServer`, `AddServeRoute`, ...) | separate packages; the probe projects reference `TimeWarp.Nuru` only |

When a source file has `#region Purpose` / `#region Design`, read it before adding or judging a
probe: it says what the API is meant to do.

To add a probe, drop `probes/<name>.cs` (a complete `Program.cs`) and add rows to
`probes/cases.tsv`:

```
probe  api  mode(run|pty|otlp)  env(KEY=VAL|-)  args  stdin(\n-separated|-)  exit  contains  not_contains
```

## Where it is invoked

- **tw-release, after publish (required).** Once `dev release` has pushed version V, run
  `nuru-consumer-check.sh --version V`. Paste `summary.md` into the release notes. A FAIL in the
  release verdict means the next beta fixes it. Doc defects go to a docs task; they do not block. A beta whose check fails is not promoted to stable.
- **tw-release, before promotion (required).** Before a stable release, the beta being promoted
  must pass. That beta is the last shipped build, so the check covers what stable will contain.
- **Doc-changing tasks (optional).** `--steps docs --docs-ref HEAD --docs-strict` checks a branch's
  docs against the latest shipped package and fails on doc defects. A snippet for an API that has not shipped yet fails until it ships.

It is not a per-task ganda walk step. A walk changes source and the check needs a published
package. A run also costs about 90 seconds and network access, and catches nothing the branch can
change, except docs.

## Troubleshooting

| Symptom | Cause |
|---------|-------|
| doctor: `Directory.Build.props would be imported` | Move the stray file, or set `NURU_VERIFY_WORK` to a folder with no MSBuild files above it |
| every probe fails with CS9137 interceptors | The package does not enable `InterceptorsNamespaces` for consumers. This is a real package defect |
| doctor: `script(1)` / `nc` is not on PATH | Install util-linux (`script`) or netcat (`nc`). Without them the REPL and telemetry cases cannot run, and a run that skipped them would not prove anything |
| REPL case times out | The REPL needs a terminal; the pty mode waits 3s for startup. Raise the sleeps in the script on a slow machine |
| telemetry case: missing service name | The app sent nothing to the listener. Check `probes/telemetry.otlp-capture.bin` |
