# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b24420540e4edb5d15334f51cba1ab6c3cf0bc9e..00680f2b0e77675084fa4d6d62bcf5ac251c83f4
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity (documentation drift). The new version floors are a step consumers must take, but the migration notes do not mention them. The readme says the steps for each release are in migration-notes.md, and its 'Next release after 4.0.0-beta.31' section covers only the release pipeline. Trigger (produced): a repo takes the next DevCli while its direct pins are older. Examples on this machine: Roslynk (Nuru beta.12, Amuru beta.2, Terminal beta.1), timewarp-builder (Amuru and Amuru.Tools beta.17), timewarp-amina and timewarp-financial (Amuru beta.15, Terminal beta.8). Impact: restore fails with NU1605, and the upgrade notes do not explain it. Fix: add a short paragraph to that section. Say that DevCli now declares TimeWarp.Nuru, TimeWarp.Terminal, TimeWarp.Mediator, TimeWarp.Amuru and TimeWarp.Amuru.Tools as dependencies, that older direct pins fail restore with NU1605, and that those pins must be raised to at least the versions DevCli requires, with Nuru at the matching DevCli version. Recurrence: none needed; restore itself enforces the floors.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/readme.md:430

Violation, constructed. The readme now says NuGet restores TimeWarp.Nuru through DevCli, which can read as if no direct Nuru reference is needed. Trigger (constructed): a project references only TimeWarp.Nuru.DevCli. All 28 org dev CLIs I found that use DevCli reference TimeWarp.Nuru directly. Impact: the nuspec excludes Build assets, so build/TimeWarp.Nuru.targets is not imported and its GenerateNuruJsonContext step does not run. Checked with one targeted command, `dotnet msbuild probe.csproj -restore -t:ResolveLockFileAnalyzers -getItem:Analyzer`, run to see whether the Nuru generator is lost. The generator still loads; the generated NuGet targets file imports TimeWarp.Nuru.targets only with a direct reference. I did not test the runtime effect. Fix if ever needed: add a readme line telling consumers to keep a direct TimeWarp.Nuru reference. Rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 review of task 669 at 00680f2b0. The implementation does what the task asks, and I found no bugs. One documentation suggestion (M1) is open, so this goes back for a fix pass.

What I checked by reading the diff and the already-built beta.32 package:
- DevCli packs its own readme. No relative file links remain, and all five linked documents exist at the reviewed commit.
- The unconditional GeneratePackageOnBuild line is gone, so the shared Release-only rule applies.
- The nuspec declares Nuru, Terminal, Mediator, Amuru and Amuru.Tools. The package has the empty lib/net11.0/_._ marker and no DLL.
- The goal restatement matches the task, so there is no misread to record.
- The recorded results cover the confirm-first probe, the consumer check against the packed package, the NU1605 result and the audit. I did not re-run the build, tests or audit.

Targeted check: the nuspec marks the dependencies exclude="Build,Analyzers", so I suspected a project referencing only DevCli would lose Nuru's source generator. I ran `dotnet msbuild probe.csproj -restore -t:ResolveLockFileAnalyzers -getItem:Analyzer` in a temporary folder, with and without a direct Nuru reference. The generator loads either way, so that is not a bug. Nuru's build targets do not flow without the direct reference, which I recorded as M2 (wontfix).

Risk: org repos that still pin older versions will fail restore when they take the next DevCli. That is the intended behavior, but the migration notes do not mention it (M1). The consumer check against the packed package was a one-time manual run; CI still compiles the source through the project's props. I added a short round 1 note to work.md.

## Reviewer detail

fix pass needed for open findings M1
