# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d714ed14b5e09f2f889809afc9ad12551cd89569..a34cfd8940cf8defb01e91651e47dc47ce448c46
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru/timewarp-nuru.csproj:54

Opportunity (deletion). The recorded reason for OpenTelemetry.Extensions.Hosting is not backed by any use, so the card's choice (write the reason, or keep the group out) is not settled for this package. Trigger (produced): every app that references TimeWarp.Nuru restores the package. Evidence: telemetry-emitter.cs uses Sdk.CreateTracerProviderBuilder, Sdk.CreateMeterProviderBuilder, the OTLP exporter extensions and the ILoggingBuilder form of AddOpenTelemetry (OpenTelemetryLoggingExtensions), never IServiceCollection.AddOpenTelemetry(). NuruAppBuilder stopped implementing IHostApplicationBuilder in 1a80c8bff (2026-01-20). The only trace of hosting left in the library is an apparently unused `global using Microsoft.Extensions.Hosting;` at source/timewarp-nuru/global-usings.cs:8. In timewarp-architecture, timewarp-dev-tools-app and timewarp-state, the projects that declare OpenTelemetry.Extensions.Hosting do so directly, and none of them references TimeWarp.Nuru. Impact: a Design region counts as intent evidence, so this comment would justify an unused dependency for a hypothetical consumer, against the org rule 'We are the primary consumer'. Fix: remove the OpenTelemetry.Extensions.Hosting PackageReference, the last two sentences' worth of comment about Hosting, the unused global using, and the PackageVersion in Directory.Packages.props if nothing else uses it. Add a changelog line for the dropped dependency, then record a new build, test and nuspec result in work.md. If the removal breaks something, keep the reference and name that concrete use in the comment instead. Recurrence: the per-group reasons in this Design region, each naming a real call site.

## Reviewer notes

Reviewed the csproj diff against the card, the goal restatement, the recommendations of the task 643 repository review, and the code each comment describes.

Confirmed reasons: Build.Tasks writes the commit metadata that AssemblyMetadataExtractor reads in the app's compilation. ITerminal is on the public builder API. GlobalUsingsAnalyzer stays private. ConfigurationEmitter emits the JSON, user secrets, environment variable and command-line sources, and ServiceResolverEmitter emits Get<T>(). The generated AddLogging setup calls LoggerFactory.Create, and logging.md documents that AddConsole() needs no extra package. TelemetryEmitter emits the SDK and OTLP calls. CapabilitySearch.SearchAsync runs nuru search through Amuru. The extractors match the Operation, Destructive and OpenWorld attributes from TimeWarp.Contracts. The existing mediator comment is unchanged, and moving the Contracts line above it has no effect.

Not confirmed: the reason for OpenTelemetry.Extensions.Hosting (M1).

The DevCli half was dropped correctly, because timewarp-nuru-devcli.csproj declares Nuru, Terminal, Mediator, Amuru and Amuru.Tools. The restatement matches the task, with no misread. The recorded results cover a comment-only change. No targeted build or test command was run. The searches behind M1 were read-only and covered this repo and the sibling org master worktrees.
