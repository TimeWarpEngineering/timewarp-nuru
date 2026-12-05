# DevCli shipped source files compile clean under TimeWarp.SourceGenerators 1.0.0-beta.21

## Description

`TimeWarp.Nuru.DevCli` ships C# source files under `content/any/`. A consuming repo
compiles them with its own analyzers. With `TimeWarp.SourceGenerators` at
`1.0.0-beta.21`, DevCli `4.0.0-beta.19` does not compile in a consumer.

Seen on timewarp-ganda task 787 (2026-12-04), which tried to move ganda's
`TimeWarp.SourceGenerators` pin from `1.0.0-beta.18` to the newest version. The walk
stopped Blocked at implement:

- 41 DevCli files under `content/any/` raise 244 TWA0023 errors (type-stem
  identifiers) and 58 TW0007 errors (file-level usings).
- Examples: `endpoints/release-command.guards.cs`,
  `services/nuget-version-service.cs`, `endpoints/audit-command.cs`.

The consumer cannot fix files a package ships, so ganda holds its pin at
`1.0.0-beta.18` (`package-pin-currency.hold` in its `.editorconfig`, citing task 787)
until a DevCli release compiles clean.

This repo pins `TimeWarp.SourceGenerators` at `1.0.0-beta.17`
(`Directory.Packages.props`), so its own build does not see these errors.

Outcome: a published `TimeWarp.Nuru.DevCli` release, after `4.0.0-beta.19`, whose
shipped source files compile with no TWA0023 and no TW0007 error under
`TimeWarp.SourceGenerators` `1.0.0-beta.21` or the newest version at the time.

## Goal (implementer restatement)

Make the C# files that `TimeWarp.Nuru.DevCli` ships under `content/any/` compile in a
consumer that uses the newest `TimeWarp.SourceGenerators` (`1.0.0-beta.21`), so the next
DevCli release unblocks ganda task 787.

Acceptance:

- `Directory.Packages.props` pins `TimeWarp.SourceGenerators` to `1.0.0-beta.21` (newest on
  the feed on 2026-12-05).
- The DevCli `content/any/` sources raise no TWA0023 or TW0007 (or any other new analyzer
  error) under that pin. Fixes are real code changes: renames, moving usings to global
  usings, and so on. No `#pragma`, `<NoWarn>`, or `.editorconfig` downgrade for these files.
- The rest of the repo builds under the new pin. TWA0023, TWA0053 and TWA0054 are turned off
  for the repo in `.editorconfig` (see Resume note). Every other diagnostic is fixed in code.
- A scratch consumer that restores a local pack of DevCli builds with no TWA0023/TW0007.
- The code snippets in the DevCli docs and changelog declare identifiers those rules accept
  (round 3 M2), so a repo that pastes them compiles under the pin.
- `./bin/dev build` and the touched tests pass. No release is cut.

## Requirements

- Move this repo's `TimeWarp.SourceGenerators` pin to the newest published version
  (`1.0.0-beta.21` or later) so the errors show here.
- Fix the diagnostics in the DevCli sources. Do not suppress them: no `#pragma`,
  `<NoWarn>`, or `.editorconfig` downgrade.
- For the rest of the repo, one `.editorconfig` opt-out is allowed: TWA0023, TWA0053 and
  TWA0054, the three rules beta.21 turned on. The opt-out carries a comment that names
  task 610, which removes it. Every other diagnostic the new version raises (TW0007 and
  any other id) is fixed in code.
- The opt-out must not hide errors in the shipped `content/any/` files. A consumer compiles
  them with its own settings, so the packed-content consumer check stays the proof: no
  TWA0023, TW0007 or TWA0054 with nothing suppressed.
- The shipped `content/any/` files are the ones that must be clean. Check the packed
  files, not only the project that builds them.
- Publishing the DevCli release waits for Steven's explicit go-ahead. The walk stops
  at the merged fix and cuts no release.

## Checklist

- [x] Pin moved to the newest `TimeWarp.SourceGenerators`
- [x] `.editorconfig` opt-out for TWA0023, TWA0053 and TWA0054 added, naming task 610
- [x] Reproduce the TWA0023 and TW0007 errors in the DevCli sources
- [x] DevCli sources fixed with no suppression
- [x] Rest of the repo builds under the new pin (TW0007 and other ids fixed in code)
- [x] Packed-content consumer check run again after the pin move
- [x] Results section updated: the Repo pin part no longer says not moved
- [x] A consumer build of the packed DevCli content shows no TWA0023 or TW0007
      (a local pack restored into a scratch consumer is enough)
- [x] `./bin/dev build` and the touched tests pass (`ganda repo audit` is the host step)

## Results

This repo now pins `TimeWarp.SourceGenerators` at 1.0.0-beta.21, the newest version on the
feed. The `TimeWarp.Nuru.DevCli` source files it ships (`source/timewarp-nuru-devcli/content/any/`,
51 files) compile with no TWA0023, TW0007 or TWA0054 in a consumer that suppresses nothing.
That was done in 0f1a4d13: flagged identifiers were renamed to end with their type name,
every file-level `using` was removed, and dated text was taken out of regions. The renames
that change DevCli members a repo can call (audit and benchmark interface parameters,
`BenchmarkComparison`, `DevBenchmarkResult`, `RepoConfig`, `PackageFeedLookup`, attestation
constants) are listed in a migration note in `source/timewarp-nuru-devcli/migration-notes.md`
(the DevCli readme's Migration Notes section moved there to keep the readme under the
500-line cap), and the readme lists the global usings a consumer must supply; that note also covers `PackageFeedsResolution`,
`PackageFeedsResolver`, the `check-version` handler, `PackagesArtifactOutcome` and
`ReleaseAttestationGuardVerdict`. The older readme snippets, `dev-audit.md` and the unreleased
changelog entry use the new names, and their code snippets declare identifiers TWA0023
accepts (`nuruApp`, `pullRequestBuildDecision`, `devAuditSummary`, `cancellationToken`).
JSON wire names are unchanged. For the rest of the repo,
`.editorconfig` turns off TWA0023, TWA0053 and TWA0054, the three rules beta.21 turned on,
with a comment naming task 610, which removes the opt-out. The three entries are added by
hand to `.timewarp/suppression-baseline.json`. Everything else beta.21 raised is fixed in
code: about 260 file-level `using` lines (TW0007) moved to each project's `global-usings.cs`
(a new one for `timewarp-nuru-build`), with type names qualified where a global using made
them ambiguous (`ParameterSyntax`, MSBuild `Task` and `TaskItem`). The new TWA0055 rule
(an override must call its base method) flagged the 16 forwarding overrides in
`NuruConsoleRouter`. They take the analyzer's own `[OmitsBaseCall(reason)]` attribute,
because calling the base `TextWriter` method would write the text a second time. The CI
DevCli consumer check (`tests/devcli-consumer-check`) now builds under beta.21: its entry point
uses `nuruApp` (TWA0023), and it sets `RepositoryRoot` to its own folder. The analyzer reports
TWA0038, TWA0053 and TWA0054 only on files the project owns, and a file under the NuGet package
root or outside both `ProjectDir` and `RepositoryRoot` is not owned. That is why a real consumer
sees no TWA0053 on package content. Moving `RepositoryRoot` puts the repo-path content outside
both roots, so the check matches a consumer with nothing suppressed. No release is cut.

### Review disposition

Round 1 (general, effort 3) raised M1 (bug): caller-facing docs still used pre-beta.21 member names. The fix pass updated those docs. Round 2 (general, effort 1) found M1 fixed. Round 3 (general, effort 3) re-checked M1 after the migration-notes move and raised M2 (bug): the usage, pull-request, and audit snippets still declared `app`, `decision`, `summary`, and `ct`, which TWA0023 rejects. The round 3 fix pass renamed them. Round 4 (general, effort 1) re-read that delta and confirmed M2 fixed, with no new findings. Disposition: clean. Counts: bug 0 open, 2 fixed, 0 wontfix; suggestion 0; nit 0. Paths: `review/review-framework.md`, `review/round-4/merged.md`, `review/disposition.md`.

### How to validate

Review round 3 fix pass (M2, docs only: `source/timewarp-nuru-devcli/readme.md`,
`dev-audit.md`, `migration-notes.md`, `changelog.md`): snippet identifiers renamed to
`nuruApp`, `pullRequestBuildDecision`, `devAuditSummary`, and `ct` to `cancellationToken`
everywhere these docs show a call.

- `./bin/dev build`: pass, 0 errors. No test file covers these markdown files, so no test ran.
- `grep -nE '\bct\)|NuruApp app|decision\.|DevAuditSummary summary'` over the three DevCli
  docs and `changelog.md`: no match.

CI fix pass (red `samples` check, run 47460289800; `tests/devcli-consumer-check` only):

- Cause, from the decompiled beta.21 analyzer: `CommentRegionAnalyzer` (TWA0053 and TWA0054)
  and `FileLengthAnalyzer` (TWA0038) return early when `SourceFileOwnership.IsOwned` is false.
  A file is not owned when it sits under `build_property.NuGetPackageRoot` (package content), or
  outside both `ProjectDir` and `RepositoryRoot`. `TypeStemIdentifierAnalyzer` (TWA0023) and
  TW0007 do not check ownership. Before the fix the check failed with 821 TWA0053 and 1 TWA0023.
- `dotnet build` in `tests/devcli-consumer-check`: pass, 0 warnings, 0 errors.
- Negative check: a `using System.Text;` added to a content file
  (`services/repo-config.cs`) gave TW0007 errors in that build. Reverted.
- `./bin/dev build`: pass, 0 errors.
- `./bin/dev verify-samples` (the rest of the `samples` stage): 68/68 samples built.

Audit fix pass (`source-file-line-cap`: the DevCli readme was 861 lines against an 821
baseline): the Migration Notes section moved unchanged to
`source/timewarp-nuru-devcli/migration-notes.md` (421 lines, headings up one level, links to
readme sections now point at `readme.md#...`). The readme keeps a two-line pointer and is 447
lines, under the 500-line cap, so its entry is removed from `.timewarp/line-cap-baseline.json`.

- `./bin/dev build`: pass, 0 warnings, 0 errors. Markdown only, so no test file covers it.

Review round 1 fix pass (M1, docs only: `source/timewarp-nuru-devcli/readme.md`,
`source/timewarp-nuru-devcli/dev-audit.md`, `changelog.md`):

- `./bin/dev build`: pass, 0 errors. No test file covers these markdown files, so no test ran.
- Each new name in the docs was checked against the content source (`check-version-config.cs`,
  `check-version-command.cs`, `package-feed-lookup.cs`, `ci-run-promotion.cs`,
  `release-attestation-guard.cs`, `dev-audit-check.cs`, `dev-benchmark.cs`).

Gates (implement pass, pin at 1.0.0-beta.21):

- `./bin/dev build`: pass, 0 errors.
- `./bin/dev self-install` (compiles `tools/dev-cli`, which includes all DevCli content): pass.
- `./bin/dev verify-samples`: 68/68 samples built.
- `dotnet build tests/ci-tests/run-ci-tests.cs` (compiles the CI multi-mode test assembly,
  no tests run): pass, 0 errors.
- No test file was edited. `./bin/dev test` takes no file argument here, so the files that
  cover the edited types ran with `dotnet run --file`, one at a time:
  - tests/timewarp-nuru-tests/generator/generator-29-h002-named-arguments.cs (HandlerValidator): Passed 4
  - tests/timewarp-nuru-tests/generator/generator-38-h002-sole-identifier-body.cs (HandlerValidator): Passed 2
  - tests/timewarp-nuru-tests/generator/generator-54-h002-nested-lambda-parameter.cs (HandlerValidator): Passed 3
  - tests/timewarp-nuru-tests/generator/generator-60-json-context-referenced-endpoints.cs (GenerateNuruJsonContextTask): Passed 3
  - tests/timewarp-nuru-tests/devcli/attestation-01-verifier.cs: Passed 30
  - tests/timewarp-nuru-tests/devcli/audit-01-runner.cs: Passed 6
  - tests/timewarp-nuru-tests/routing/routing-35-call-context.cs (NuruConsoleRouter): does not
    compile standalone because of RCS1021 at line 148, a line that is the same on master and
    that this change does not touch. It compiled in the CI multi-mode assembly above, and CI
    runs it. The router change adds attributes only.
- Packed-content consumer check, run again after the pin move (scratch project outside the
  repo, no `.editorconfig`, `TreatWarningsAsErrors`, `TimeWarp.SourceGenerators`
  1.0.0-beta.21, the global usings listed in the readme, both opt-in benchmark files):
  local pack `TimeWarp.Nuru.DevCli` 4.0.0-local.6092 built with 0 errors, and the compile
  included all 51 content files from the package path. TWA0023, TWA0053, TWA0054, TWA0055
  and TW0007 are all on there.
- Earlier pass (0f1a4d13, pin at beta.17): all 39 files in tests/timewarp-nuru-tests/devcli/
  passed. Control: published `TimeWarp.Nuru.DevCli` 4.0.0-beta.19 in the same consumer gives
  250 TWA0023 + 61 TW0007.

Smoke: `dotnet pack source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj -p:Version=4.0.0-local.1 -o <feed>`,
then build a net11.0 project outside the repo that references `TimeWarp.Nuru.DevCli`
4.0.0-local.1 from `<feed>`, `TimeWarp.Nuru` 4.0.0-beta.19, `TimeWarp.Amuru` and
`TimeWarp.Amuru.Tools` 3.0.0-beta.12, and `TimeWarp.SourceGenerators` 1.0.0-beta.21, with
`TreatWarningsAsErrors`, the readme's global usings, and `UseMicrosoftDependencyInjection()`.
Expect: 0 errors, and no TWA0023, TW0007 or TWA0054 from any
`timewarp.nuru.devcli/.../content/any/` file. Then `./bin/dev build` in the repo.
Expect: 0 errors with the pin at 1.0.0-beta.21.

## Resume note

2026-12-05: Steven chose option 2. Move the pin to `1.0.0-beta.21` and add an `.editorconfig`
opt-out for TWA0023, TWA0053 and TWA0054 only, so this task ships and stops blocking
timewarp-ganda 787. Task 610 removes the opt-out and fixes the repo. The DevCli content work
in 0f1a4d13 stands; do not redo it. The Blocked and Parked sections below are answered by
this note.

why: Steven 2026-12-05 "2 for now and create a task to go to 1 but at least we won't be
blocking others."

## CI fix note

2026-12-05: PR #444 is red on the `samples` check (run 47460289800). The step that builds
`tests/devcli-consumer-check` fails with two kinds of error under the beta.21 pin:

- TWA0023 at `tests/devcli-consumer-check/program.cs(7,9)`: identifier `app` must end with
  `NuruApp`. Fix by renaming.
- TWA0053 on 821 comments in `source/timewarp-nuru-devcli/content/any/` (for example
  `services/windows-exe-replace.cs`, `services/repo-config.cs`). That project sets
  `DiscoverEditorConfigFiles=false`, so the repo opt-out does not reach it, and it compiles
  the content from the repo path, not from a package.

The scratch check in Results found TWA0053 does not fire on package content in a real
consumer. First confirm why (what makes the analyzer skip package content). Then make
`tests/devcli-consumer-check` match what a consumer sees: prefer reproducing that same
condition; if that is not practical, add TWA0053 alone to that project's `NoWarn` with a
comment that says why and names task 610. Do not suppress TWA0023, TW0007 or TWA0054 there.
Run `dotnet build` in `tests/devcli-consumer-check` before finishing, and run every other
command the `samples` stage in `.github/workflows/workflow.yml` runs.

why: Steven 2026-12-05 chose the opt-out for now; this extends it to the one check the
repo `.editorconfig` cannot reach.

## Session

- Created: 95ce3a9f-d888-48b9-a1bb-852cef4f4e01 (2026-12-04)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session e70ff591-c27d-425d-bd4a-40a3b97e31aa, max-turns 500, Blocked — 2026-12-04T23:58:20Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e1fefd7d-4b7d-4fae-93ca-c2db854adacf, max-turns 500, Done — 2026-12-05T00:42:53Z
- Review oracle: general, effort 3, round 1 open (M1). Cursor Grok. Host did not pass a vendor session id. 2026-12-05
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 1e10730c-984e-4bc7-a7bf-2875e414ded3, max-turns 200, artifacts general.md, merged.md — 2026-12-05T00:54:59Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ed3b272f-9f50-4d8a-bfe9-61bd067ee02c, max-turns 500, Done — 2026-12-05T01:08:40Z
- Review oracle: general, effort 1, round 2 clean (M1 fixed, no new findings). Cursor Grok. Host did not pass a vendor session id. 2026-12-05
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 214d74e0-2542-4336-994c-449d005caa05, max-turns 500, Done — 2026-12-05T01:29:48Z
- Review oracle: general, effort 3, round 3 open (M2). Cursor Grok. Host did not pass a vendor session id. 2026-12-05
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 19d8b725-16b8-42a6-bb5d-d63a551d0dc1, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-05T01:37:40Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4f8caa53-1c42-44ea-bfa2-ff6bc14837ef, max-turns 500, Done — 2026-12-05T01:39:52Z
- Review oracle: general, effort 1, round 4 clean (M1 and M2 fixed, no new findings). Cursor Grok. Host did not pass a vendor session id. 2026-12-05

## Review

- Round 1: M1 fixed in the fix pass (docs renames)
- Round 2: M1 still fixed
- Round 3: M2 fixed in the fix pass (snippet identifiers)
- Round 4: Done
## Notes

- Review round 1: `review/round-1/merged.md` M1 fixed.
- Review round 2: `review/round-2/merged.md`. That clean disposition is superseded by round 3.
- Review round 3: `review/round-3/merged.md`. M2 fixed in the round 3 fix pass.
- Review round 4: `review/round-4/merged.md`. Disposition clean (`review/disposition.md`).
- Blocks TimeWarpEngineering/timewarp-ganda task 787 (adopt the newest
  `TimeWarp.SourceGenerators`). After the DevCli release, 787 re-walks.
- The error counts come from the 787 walk's Blocked report, not from a run in this
  repo. The first checklist step reproduces them here.
- why: Steven 2026-12-04 launched ganda 787; its walk reported the fix belongs here.

## Blocked

2026-12-04: Steven decides the repo pin. Option 1: narrow task 609 to the DevCli content (done and pushed in 0f1a4d13) and split the TimeWarp.SourceGenerators 1.0.0-beta.21 pin move into its own task. Option 2: allow this repo an .editorconfig opt-out for TWA0023, TWA0053 and TWA0054, the rules beta.17 left off. Beta.21 turns them on and the repo build fails with about 20,000 errors in timewarp-nuru-analyzers alone; about 30,000 comment lines are affected repo-wide.

## Parked

2026-12-05 at merge: PR #444 CI is red; refusing merge. check 'samples' (run 47460289800) concluded failure.

No failing command output.
