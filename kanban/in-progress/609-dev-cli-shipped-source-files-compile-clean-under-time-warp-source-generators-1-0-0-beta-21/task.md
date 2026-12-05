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

- [ ] Pin moved to the newest `TimeWarp.SourceGenerators`
- [ ] `.editorconfig` opt-out for TWA0023, TWA0053 and TWA0054 added, naming task 610
- [x] Reproduce the TWA0023 and TW0007 errors in the DevCli sources
- [x] DevCli sources fixed with no suppression
- [ ] Rest of the repo builds under the new pin (TW0007 and other ids fixed in code)
- [ ] Packed-content consumer check run again after the pin move
- [ ] Results section updated: the Repo pin part no longer says not moved
- [x] A consumer build of the packed DevCli content shows no TWA0023 or TW0007
      (a local pack restored into a scratch consumer is enough)
- [x] `./bin/dev build` and the touched tests pass (`ganda repo audit` is the host step)

## Results

The shipped `TimeWarp.Nuru.DevCli` content (`source/timewarp-nuru-devcli/content/any/`, 51
files) now compiles with no TWA0023, TW0007 or TWA0054 under `TimeWarp.SourceGenerators`
1.0.0-beta.21, the newest version on the feed. Every flagged identifier was renamed to end
with its type name, every file-level `using` was removed (namespaces all known consumers
import globally are dropped, everything else is fully qualified), and dated text was removed
from regions. Nothing is suppressed. The renames that change DevCli members a repo can call
(audit and benchmark interface parameters, `BenchmarkComparison`, `DevBenchmarkResult`,
`RepoConfig`, `PackageFeedLookup`, attestation constants) are listed in a new migration note
in the DevCli readme, which also lists the global usings a consumer must supply. JSON wire
names are unchanged: serialized records keep explicit `JsonPropertyName` values. The repo's
own `TimeWarp.SourceGenerators` pin stays at 1.0.0-beta.17; see Repo pin.

### Repo pin (not moved)

With the pin at 1.0.0-beta.21, `./bin/dev build` stops in the first project,
`timewarp-nuru-analyzers`, with 20,348 errors: TWA0053 14,958, TWA0023 5,232, TW0007 156,
TWA0054 2. Beta.21 turned TWA0023, TWA0053 and TWA0054 on by default; under beta.17 they were
off. TWA0053 reports every `//`, `/* */` and `///` comment outside Purpose, Design or Open
Questions regions. The repo has about 30,000 comment lines (source 18,419, tests 8,958,
samples 1,965, tools 623), including the XML docs on the public API. TWA0023 has no code fix.
Clearing that without an `.editorconfig` opt-out, which this task forbids, is a repo-wide
rewrite. It needs a decision: split the pin move into its own task, or allow an opt-out for
the rules beta.17 left off.

### How to validate

Gates:

- `./bin/dev build`: pass (0 errors), pin at 1.0.0-beta.17.
- `./bin/dev self-install` (compiles `tools/dev-cli`, which includes all DevCli content): pass.
- `./bin/dev test` takes no file argument here, so each test file ran with `dotnet run --file`,
  one at a time. All are standalone runfiles (`#if !JARIBU_MULTI`).
  - tests/timewarp-nuru-tests/devcli/attestation-01-verifier.cs: Passed 30 (also fixed two
    analyzer errors on untouched lines: IDE1006 const local name, RCS1123 parentheses)
  - tests/timewarp-nuru-tests/devcli/attestation-02-openssl-verify.cs: Passed 1
  - tests/timewarp-nuru-tests/devcli/attestation-03-mode-resolution.cs: Passed 18
  - tests/timewarp-nuru-tests/devcli/audit-01-runner.cs: Passed 6
  - tests/timewarp-nuru-tests/devcli/audit-03-pass-cache-and-subset.cs: Passed 14
  - tests/timewarp-nuru-tests/devcli/benchmark-01-comparison.cs: Passed 9
  - tests/timewarp-nuru-tests/devcli/benchmark-02-runner.cs: Passed 9
  - tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs: Passed 9
  - tests/timewarp-nuru-tests/devcli/check-version-07b-endpoint-declared-feeds.cs: Passed 2
  - tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs: Passed 16
  - tests/timewarp-nuru-tests/devcli/check-version-09b-declared-feed-lookup.cs: Passed 10
  - tests/timewarp-nuru-tests/devcli/promotion-02-artifact-selection.cs: Passed 8
  - tests/timewarp-nuru-tests/devcli/promotion-04-json-parse.cs: Passed 6
  - tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs: Passed 22
  - tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs: Passed 7
  - The other 24 files in tests/timewarp-nuru-tests/devcli/ (they cover the renamed
    production code): all pass.
- Packed-content consumer check (scratch project outside the repo, `TreatWarningsAsErrors`,
  `TimeWarp.SourceGenerators` 1.0.0-beta.21, the minimal global usings listed in the readme):
  - local pack `TimeWarp.Nuru.DevCli` 4.0.0-local.609: build pass, 0 errors, 0 warnings; the
    compile included all 51 content files from the package path.
  - control, published `TimeWarp.Nuru.DevCli` 4.0.0-beta.19: 250 TWA0023 + 61 TW0007.

Smoke: `dotnet pack source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj -p:Version=4.0.0-local.1 -o <feed>`,
then build a net11.0 project that references `TimeWarp.Nuru.DevCli` 4.0.0-local.1 from
`<feed>` and `TimeWarp.SourceGenerators` 1.0.0-beta.21 with `TreatWarningsAsErrors`.
Expect: no TWA0023 and no TW0007 from any `timewarp.nuru.devcli/.../content/any/` file.

## Resume note

2026-12-05: Steven chose option 2. Move the pin to `1.0.0-beta.21` and add an `.editorconfig`
opt-out for TWA0023, TWA0053 and TWA0054 only, so this task ships and stops blocking
timewarp-ganda 787. Task 610 removes the opt-out and fixes the repo. The DevCli content work
in 0f1a4d13 stands; do not redo it. The Blocked and Parked sections below are answered by
this note.

why: Steven 2026-12-05 "2 for now and create a task to go to 1 but at least we won't be
blocking others."

## Session

- Created: 95ce3a9f-d888-48b9-a1bb-852cef4f4e01 (2026-12-04)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session e70ff591-c27d-425d-bd4a-40a3b97e31aa, max-turns 500, Blocked — 2026-12-04T23:58:20Z

## Notes

- Blocks TimeWarpEngineering/timewarp-ganda task 787 (adopt the newest
  `TimeWarp.SourceGenerators`). After the DevCli release, 787 re-walks.
- The error counts come from the 787 walk's Blocked report, not from a run in this
  repo. The first checklist step reproduces them here.
- why: Steven 2026-12-04 launched ganda 787; its walk reported the fix belongs here.

## Blocked

2026-12-04: Steven decides the repo pin. Option 1: narrow task 609 to the DevCli content (done and pushed in 0f1a4d13) and split the TimeWarp.SourceGenerators 1.0.0-beta.21 pin move into its own task. Option 2: allow this repo an .editorconfig opt-out for TWA0023, TWA0053 and TWA0054, the rules beta.17 left off. Beta.21 turns them on and the repo build fails with about 20,000 errors in timewarp-nuru-analyzers alone; about 30,000 comment lines are affected repo-wide.

## Parked

2026-12-04 at implement: Steven decides the repo pin. Option 1: narrow task 609 to the DevCli content (done and pushed in 0f1a4d13) and split the TimeWarp.SourceGenerators 1.0.0-beta.21 pin move into its own task. Option 2: allow this repo an .editorconfig opt-out for TWA0023, TWA0053 and TWA0054, the rules beta.17 left off. Beta.21 turns them on and the repo build fails with about 20,000 errors in timewarp-nuru-analyzers alone; about 30,000 comment lines are affected repo-wide.

No failing command output.
