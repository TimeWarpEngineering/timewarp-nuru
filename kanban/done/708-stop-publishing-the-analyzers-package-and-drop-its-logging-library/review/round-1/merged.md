# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8079b1dc4550a47f8280fcd7d0bfcb1eab88b9ce..d5bdda81724092110f74d5bb9a62b228536ecb11
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:96

Opportunity. The DevCli consumer check now compiles the shipped content with an older generator than the repo and its consumers use. Trigger (produced): this change raises the central TimeWarp.SourceGenerators pin to 1.0.0-beta.24 (Directory.Packages.props:29), but this project keeps VersionOverride="1.0.0-beta.23". The comment above it says to compile with the newest generator consumers use and to raise it when consumers move. The master Directory.Packages.props of timewarp-ganda, timewarp-jaribu and timewarp-muundo already pins beta.24. Impact: a beta.24 rule that fires on DevCli content under consumer settings (no .editorconfig, warnings as errors) would pass this check and break those repos, which is the failure task 637 added the override to prevent. Fix: delete the VersionOverride item so the check follows the central pin, and shorten the comment to match, or raise the override to 1.0.0-beta.24. Then build this one project and record the result in work.md. Recurrence: with no override, the check cannot fall behind the central pin. Targeted command run: `dotnet build tests/devcli-consumer-check/devcli-consumer-check.csproj`, to check whether the opt-in DevCli files compile against Amuru beta.19 under consumer settings. It passed with 0 warnings and 0 errors, but on beta.23, so beta.24 is not covered here.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity (documentation drift). The changelog and the DevCli migration notes do not cover two changes consumers will see. Trigger (produced): the next release stops publishing TimeWarp.Nuru.Analyzers, and the DevCli content now calls RunTarget.File, the Verbosity enum and the numeric Download run id, so it requires TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.19 and TimeWarp.Terminal 2.0.0-beta.11. Nothing under [Unreleased] in changelog.md mentions either change. The migration notes section "Next release after 4.0.0-beta.31" only says to raise outdated pins to what DevCli requires, without versions. The previous Amuru minimum (beta.9, task 598) was recorded in both files. Impact: a repo with a lower direct pin fails restore with NU1605 or fails to compile the content, and the notes do not name the version to use. A user of the analyzers package is not told that it is retired and that TimeWarp.Nuru already carries the analyzer. Fix: under Removed in changelog.md, add that TimeWarp.Nuru.Analyzers is no longer published and that its reference should be deleted because TimeWarp.Nuru includes the analyzer. Under Changed, add the DevCli minimums of Amuru and Amuru.Tools 3.0.0-beta.19. In migration-notes.md, name the minimum Amuru, Amuru.Tools and Terminal versions beside the existing NU1605 paragraph. Recurrence: none proposed; this is release-note judgment.

## Reviewer summary

Round 1 found no bugs and two open suggestions, so the task needs a fix pass before it can finish.

Both card items are done. The analyzer project is no longer packable and its packing items are gone. The logging DLL, its two package references and their NU1510 exceptions, the shared TFM property, the layout entry and the three CS8785 suppressions are deleted. CS8785 is now an error across the tests, including the test apps, which turn off general warnings-as-errors.

I inspected the locally built packages. TimeWarp.Nuru carries only the analyzer and the decompiler under analyzers/dotnet/cs, and no separate analyzers package exists. The DevCli package requires both Amuru packages at 3.0.0-beta.19. No old Amuru calls remain in source, tools, tests, runfiles or samples.

M1: the DevCli consumer check still compiles the shipped content with SourceGenerators beta.23, although this change moves the repo to beta.24 and ganda, jaribu and muundo already use it.
M2: the changelog and the DevCli migration notes do not mention the retired package or the new Amuru minimum.

I ran one targeted command, `dotnet build tests/devcli-consumer-check/devcli-consumer-check.csproj`, because the recorded results do not name that project and it compiles the opt-in DevCli files under consumer settings. It passed with 0 warnings and 0 errors, still on beta.23. I did not run the full build, the full tests or the audit. The implementer's record covers the build, the audit and the targeted tests, and leaves the full suites to CI.

The branch is 45 commits behind master, and a trial merge showed no conflicts. The change also moves TimeWarp.Contracts from beta.40 to beta.41, which the results do not mention. Its Mediator dependency is unchanged. The published analyzer versions still need manual unlisting. I recorded one misread under Learnings: the restatement left out merging master first and giving the package update its own commit.

## Reviewer detail

fix pass needed for open findings M1, M2
