# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2e6fce6f817d34bf217bb2b0203037274101babc..39f58e702599fc6a4d390bf4e97593c26b510fe7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: open

- Location: Directory.Packages.props:109

Opportunity. This change made the comment on the Microsoft.Build.Utilities.Core pin false. It still says "The build-task payload still copies Microsoft.Build.Framework.dll; the nupkg layout gate checks it." Trigger (produced): anyone reading the pin's rationale at the next version bump. timewarp-nuru.csproj no longer packs that DLL, and NupkgLayoutCheck.NuruRequiredPackageEntries no longer lists it. Impact: the comment names a payload file and a safety gate that no longer exist, and it hides that the SDK's MSBuild now supplies these assemblies at run time. Fix: replace that sentence with one saying the package does not ship the MSBuild assemblies and the consumer's SDK supplies them. Recurrence: none needed beyond the existing csproj and layout-check parity test; this is comment drift only.

## Reviewer notes

Reviewed the four product files in the diff, the full task source and targets file, the analyzer and build-task project files, the package pins, the SDK's own Roslyn property definitions, the locally packed beta.32 package, and the recorded Results.

Correctness: the task loads Microsoft.CodeAnalysis and then Microsoft.CodeAnalysis.CSharp into its own load context before the method that uses Roslyn is compiled. The analyzer and decompiler DLLs loaded in that context therefore resolve to the same Roslyn. A missing or wrong folder throws inside the existing try block and fails the build with a clear error, not silently. In-repo builds use the same targets file, so they exercise the SDK load path too. An SDK with a Roslyn older than the pin could not load the analyzer before this change either, so the minimum SDK does not change.

Visual Studio MSBuild: there RoslynTargetsPath points to Roslyn/binfx, so the bincore path would not resolve. The task is a net11.0 DLL with no .NET task host declared, so I do not expect it to have loaded there before; I did not test this. No workflow or tool in the repo calls that MSBuild, and work.md records that it was not tested.

Packaging: the csproj pack list, the layout check and the actual package contents agree. The recorded byte saving is exact, and the recorded medians match the listed timings.

Record: build, the four targeted test files, the audit and a consumer smoke comparison are recorded and cover the change. No targeted command was needed. The changelog has no entry for the smaller package; I did not raise that because consumers need to do nothing.

Conclusion: the implementation is sound. One stale comment, M1, should be corrected.
