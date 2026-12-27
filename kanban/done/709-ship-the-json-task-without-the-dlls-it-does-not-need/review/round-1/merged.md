# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2e6fce6f817d34bf217bb2b0203037274101babc..39f58e702599fc6a4d390bf4e97593c26b510fe7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: Directory.Packages.props:109

Opportunity. This change made the comment on the Microsoft.Build.Utilities.Core pin false. It still says "The build-task payload still copies Microsoft.Build.Framework.dll; the nupkg layout gate checks it." Trigger (produced): anyone reading the pin's rationale at the next version bump. timewarp-nuru.csproj no longer packs that DLL, and NupkgLayoutCheck.NuruRequiredPackageEntries no longer lists it. Impact: the comment names a payload file and a safety gate that no longer exist, and it hides that the SDK's MSBuild now supplies these assemblies at run time. Fix: replace that sentence with one saying the package does not ship the MSBuild assemblies and the consumer's SDK supplies them. Recurrence: none needed beyond the existing csproj and layout-check parity test; this is comment drift only.

## Reviewer summary

Round 1 found no bugs in the product change and one open nit, so I am asking for a small fix pass. The change drops eight DLLs from build/net11.0 and has the JSON context task load Roslyn from the SDK's Roslyn/bincore folder.

**Checked by reading, with no gates run:**
- **Goal:** the implementer's goal matches the card, so there is no misread. Both the "confirm first" comparison and the repeated timings are recorded in work.md.
- **Size:** the eight DLLs in the task's Release output add up to exactly 12,247,912 bytes, as recorded.
- **Package:** the local beta.32 package has only the task, analyzer and decompiler DLLs under build/net11.0, which matches the layout check.
- **Roslyn version:** SDK 11.0.101 ships Microsoft.CodeAnalysis 5.12.0.0, the same version the repo pins.
- **SDK path:** under `dotnet` MSBuild, `$(RoslynTargetsPath)/bincore` is the SDK's own core Roslyn folder.

**Open finding M1 (nit):** a comment in Directory.Packages.props still says the package copies Microsoft.Build.Framework.dll and that the layout check verifies it. This change made both statements false.

**Remaining risk:** Visual Studio's MSBuild is untested. work.md says so, and I found no workflow or tool in the repo that calls it.

## Reviewer detail

fix pass needed for open findings M1
