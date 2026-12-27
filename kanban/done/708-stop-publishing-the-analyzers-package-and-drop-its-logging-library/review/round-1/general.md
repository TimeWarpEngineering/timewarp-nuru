# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8079b1dc4550a47f8280fcd7d0bfcb1eab88b9ce..d5bdda81724092110f74d5bb9a62b228536ecb11
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:96

Opportunity. The DevCli consumer check now compiles the shipped content with an older generator than the repo and its consumers use. Trigger (produced): this change raises the central TimeWarp.SourceGenerators pin to 1.0.0-beta.24 (Directory.Packages.props:29), but this project keeps VersionOverride="1.0.0-beta.23". The comment above it says to compile with the newest generator consumers use and to raise it when consumers move. The master Directory.Packages.props of timewarp-ganda, timewarp-jaribu and timewarp-muundo already pins beta.24. Impact: a beta.24 rule that fires on DevCli content under consumer settings (no .editorconfig, warnings as errors) would pass this check and break those repos, which is the failure task 637 added the override to prevent. Fix: delete the VersionOverride item so the check follows the central pin, and shorten the comment to match, or raise the override to 1.0.0-beta.24. Then build this one project and record the result in work.md. Recurrence: with no override, the check cannot fall behind the central pin. Targeted command run: `dotnet build tests/devcli-consumer-check/devcli-consumer-check.csproj`, to check whether the opt-in DevCli files compile against Amuru beta.19 under consumer settings. It passed with 0 warnings and 0 errors, but on beta.23, so beta.24 is not covered here.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity (documentation drift). The changelog and the DevCli migration notes do not cover two changes consumers will see. Trigger (produced): the next release stops publishing TimeWarp.Nuru.Analyzers, and the DevCli content now calls RunTarget.File, the Verbosity enum and the numeric Download run id, so it requires TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.19 and TimeWarp.Terminal 2.0.0-beta.11. Nothing under [Unreleased] in changelog.md mentions either change. The migration notes section "Next release after 4.0.0-beta.31" only says to raise outdated pins to what DevCli requires, without versions. The previous Amuru minimum (beta.9, task 598) was recorded in both files. Impact: a repo with a lower direct pin fails restore with NU1605 or fails to compile the content, and the notes do not name the version to use. A user of the analyzers package is not told that it is retired and that TimeWarp.Nuru already carries the analyzer. Fix: under Removed in changelog.md, add that TimeWarp.Nuru.Analyzers is no longer published and that its reference should be deleted because TimeWarp.Nuru includes the analyzer. Under Changed, add the DevCli minimums of Amuru and Amuru.Tools 3.0.0-beta.19. In migration-notes.md, name the minimum Amuru, Amuru.Tools and Terminal versions beside the existing NU1605 paragraph. Recurrence: none proposed; this is release-note judgment.

## Reviewer notes

Reviewed the full product diff from merge base 8079b1dc4 to d5bdda817 against the card, the resume note and the implementer restatement.

Packaging: IsPackable is false on the analyzer project and its packing items and package metadata are removed. The decompiler DLL is still copied to the analyzer output, which timewarp-nuru.csproj needs because it packs that file by path. The csproj pack items and NupkgLayoutCheck.NuruRequiredPackageEntries agree. In the locally built packages, TimeWarp.Nuru has only the analyzer and the decompiler under analyzers/dotnet/cs, there is no separate analyzers package, and the DevCli nuspec requires both Amuru packages at beta.19.

Logging: every ILogger use in the parsing sources that the analyzer compiles sits behind !ANALYZER_BUILD, and a string search of the packed analyzer DLL found no Extensions.Logging reference. The remaining NullLogger names in the emitters are text in generated consumer code.

CS8785: no suppression remains. tests/Directory.Build.props treats warnings as errors and the test folders import it. The test apps turn that off and promote CS8785 explicitly.

Amuru beta.19: no DotNetRunBuilder WithFile call or string verbosity remains. The remaining WithProject calls are on build, clean, restore and MSBuild builders. The one Download call passes the long run id. analyze-command passes no tool separator of its own, and no excluded_files setting remains. The lambda renames in four test files change names only and weaken no assertion.

Record: the results cover self-install, the build, the audit and the affected targeted tests, and leave the suite runners to CI. The DevCli consumer check was not named, so I built that one project and it passed. The restatement left out two resume-note instructions, recorded under Learnings.

Conclusion: correct as written, no bugs. Two suggestions are open: the stale generator override in the consumer check (M1) and the missing changelog and migration notes (M2).
