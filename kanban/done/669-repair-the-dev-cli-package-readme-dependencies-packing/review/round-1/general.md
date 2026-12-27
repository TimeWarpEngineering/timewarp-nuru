# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b24420540e4edb5d15334f51cba1ab6c3cf0bc9e..00680f2b0e77675084fa4d6d62bcf5ac251c83f4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity (documentation drift). The new version floors are a step consumers must take, but the migration notes do not mention them. The readme says the steps for each release are in migration-notes.md, and its 'Next release after 4.0.0-beta.31' section covers only the release pipeline. Trigger (produced): a repo takes the next DevCli while its direct pins are older. Examples on this machine: Roslynk (Nuru beta.12, Amuru beta.2, Terminal beta.1), timewarp-builder (Amuru and Amuru.Tools beta.17), timewarp-amina and timewarp-financial (Amuru beta.15, Terminal beta.8). Impact: restore fails with NU1605, and the upgrade notes do not explain it. Fix: add a short paragraph to that section. Say that DevCli now declares TimeWarp.Nuru, TimeWarp.Terminal, TimeWarp.Mediator, TimeWarp.Amuru and TimeWarp.Amuru.Tools as dependencies, that older direct pins fail restore with NU1605, and that those pins must be raised to at least the versions DevCli requires, with Nuru at the matching DevCli version. Recurrence: none needed; restore itself enforces the floors.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/readme.md:430

Violation, constructed. The readme now says NuGet restores TimeWarp.Nuru through DevCli, which can read as if no direct Nuru reference is needed. Trigger (constructed): a project references only TimeWarp.Nuru.DevCli. All 28 org dev CLIs I found that use DevCli reference TimeWarp.Nuru directly. Impact: the nuspec excludes Build assets, so build/TimeWarp.Nuru.targets is not imported and its GenerateNuruJsonContext step does not run. Checked with one targeted command, `dotnet msbuild probe.csproj -restore -t:ResolveLockFileAnalyzers -getItem:Analyzer`, run to see whether the Nuru generator is lost. The generator still loads; the generated NuGet targets file imports TimeWarp.Nuru.targets only with a direct reference. I did not test the runtime effect. Fix if ever needed: add a readme line telling consumers to keep a direct TimeWarp.Nuru reference. Rationale: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the csproj and readme changes, the shared packing props, the packed beta.32 nuspec and file list, the build order in tools/dev-cli, the consumer check project, the migration notes, and the version pins in org repos that use DevCli. All three card items are implemented as asked, and the goal restatement matches the task. The dependency versions in the nuspec match the central package versions and the sibling Nuru version. The marker file is created during the build and is a reasonable answer to NU5128 for a source-only package. DevCli is built last, after Nuru, so the new project reference fits the build order. A targeted probe cleared the suspicion that the excluded Analyzers assets would drop Nuru's generator. The recorded validation covers the change. One suggestion is open: the migration notes need the new version floors (M1). One constructed nit is recorded as wontfix (M2). No bugs found.
