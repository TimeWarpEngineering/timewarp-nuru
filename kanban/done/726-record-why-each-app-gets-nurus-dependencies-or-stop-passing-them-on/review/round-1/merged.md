# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d714ed14b5e09f2f889809afc9ad12551cd89569..a34cfd8940cf8defb01e91651e47dc47ce448c46
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/timewarp-nuru.csproj:54

Opportunity (deletion). The recorded reason for OpenTelemetry.Extensions.Hosting is not backed by any use, so the card's choice (write the reason, or keep the group out) is not settled for this package. Trigger (produced): every app that references TimeWarp.Nuru restores the package. Evidence: telemetry-emitter.cs uses Sdk.CreateTracerProviderBuilder, Sdk.CreateMeterProviderBuilder, the OTLP exporter extensions and the ILoggingBuilder form of AddOpenTelemetry (OpenTelemetryLoggingExtensions), never IServiceCollection.AddOpenTelemetry(). NuruAppBuilder stopped implementing IHostApplicationBuilder in 1a80c8bff (2026-01-20). The only trace of hosting left in the library is an apparently unused `global using Microsoft.Extensions.Hosting;` at source/timewarp-nuru/global-usings.cs:8. In timewarp-architecture, timewarp-dev-tools-app and timewarp-state, the projects that declare OpenTelemetry.Extensions.Hosting do so directly, and none of them references TimeWarp.Nuru. Impact: a Design region counts as intent evidence, so this comment would justify an unused dependency for a hypothetical consumer, against the org rule 'We are the primary consumer'. Fix: remove the OpenTelemetry.Extensions.Hosting PackageReference, the last two sentences' worth of comment about Hosting, the unused global using, and the PackageVersion in Directory.Packages.props if nothing else uses it. Add a changelog line for the dropped dependency, then record a new build, test and nuspec result in work.md. If the removal breaks something, keep the reference and name that concrete use in the comment instead. Recurrence: the per-group reasons in this Design region, each naming a real call site.

## Reviewer summary

I reviewed commit a34cfd894, which adds a Design region and per-group comments to timewarp-nuru.csproj, moves the TimeWarp.Contracts line, and changes no package or version. One finding is open, so the walk needs a fix pass.

M1: the reason given for OpenTelemetry.Extensions.Hosting has no support in the code. Nuru's generated telemetry never calls that package. NuruAppBuilder stopped implementing IHostApplicationBuilder in January 2026. The org projects I found that use the package declare it themselves. The card asks for a real reason or for the group to be kept out, so the recommended fix is to remove the reference and its leftover global using.

The other reasons match the code: Build.Tasks, Terminal, GlobalUsingsAnalyzer, Configuration, Logging, the OpenTelemetry SDK and OTLP exporter, Amuru, Contracts and Mediator. Dropping the DevCli half is correct, because DevCli already declares all five packages. The goal restatement matches the task, so I recorded no misread.

I ran no build, test, audit or hook. I relied on the implementer's record, which covers this comment-only change. If the fix removes the package, the build, tests and package dependency list need to be recorded again.

Possible follow-up outside this card: samples/aspire-otel/overview.md still says NuruAppBuilder implements IHostApplicationBuilder, which is no longer true.

## Reviewer detail

fix pass needed for open findings M1
