# Remove the TWA0023 TWA0053 TWA0054 opt-out and fix the repo under TimeWarp.SourceGenerators 1.0.0-beta.21

## Description

Task 609 moves this repo's `TimeWarp.SourceGenerators` pin from `1.0.0-beta.17` to
`1.0.0-beta.21`. Beta.21 turns on three rules that beta.17 left off, and the repo does not
build with them on. So that 609 could ship the DevCli fix that timewarp-ganda task 787 waits
for, Steven allowed 609 a temporary `.editorconfig` opt-out for those three rules
(2026-12-05). This task removes that opt-out and fixes the code.

The rules, with the counts 609 measured in the first project that fails
(`timewarp-nuru-analyzers`) with the pin at beta.21 and no opt-out:

- **TWA0053**, a comment outside a Purpose, Design or Open Questions region: 14,958 errors.
  It reports every `//`, `/* */` and `///` comment, including the XML docs on the public API.
- **TWA0023**, an identifier must end with its type name: 5,232 errors. It has no code fix.
- **TWA0054**, a date or task number in those regions: 2 errors.

Other projects fail after that one, so the repo-wide total is higher. The repo has about
30,000 comment lines: source 18,419, tests 8,958, samples 1,965, tools 623.

Outcome: the three rules are on at their beta.21 default severity across the repo, with no
`.editorconfig` opt-out, no `#pragma` and no `<NoWarn>`, and the build and CI tests pass.

## Requirements

- Remove the opt-out for TWA0023, TWA0053 and TWA0054 that task 609 added to `.editorconfig`.
- Fix the code. Do not suppress.
- The shipped DevCli content under `source/timewarp-nuru-devcli/content/any/` is already
  clean of TWA0023, TW0007 and TWA0054 (task 609). Keep it clean. It still has 821 comments
  that raise TWA0053 when compiled from the repo path. Fix those too.
- `tests/devcli-consumer-check` sets `DiscoverEditorConfigFiles=false`, so the repo
  `.editorconfig` does not reach it. If task 609 gave that project its own TWA0053
  exemption, remove it here.
- TWA0023 renames change public names in `TimeWarp.Nuru` packages. List each renamed public
  member in the release notes or readme of its package. A breaking change to a stable package
  stops at the pull request.
- TWA0053 removes the XML docs from the public API. Decide where that text goes before
  deleting it (TWA002 names a markdown file as the place). Record the decision in this card.
- A solution-wide `dotnet format` sweep skips `source/timewarp-nuru-devcli/content` and
  `tools/dev-cli`. Check both by hand, then run `dev self-install`.
- The size is large. Split it into child tasks by rule or by project if one walk cannot
  carry it.

## Goal (implementer restatement)

Get the repo to build with TWA0023, TWA0053 and TWA0054 at their beta.21 default severity,
with the task 609 `.editorconfig` opt-out gone, by fixing code rather than suppressing it.
The card allows a split into child tasks when one walk cannot carry it, and asks for the
error counts, a decision on where XML doc text goes, and a list of renamed public members.

Acceptance for this walk:

- Errors counted per rule and per project with the opt-out off.
- The doc-text decision recorded on this card.
- The split decided; follow-up tasks filed with specs, counts and the order they run in.
- Whatever this walk fixes is fixed in code, its opt-out line is removed, and
  `./bin/dev build` passes with the remaining opt-out lines in place.

## Checklist

- [x] Count the errors per rule and per project with the opt-out removed
- [x] Decide where public API documentation goes once XML doc comments are gone
- [x] Decide whether to split into child tasks (split into 619 to 625)
- [x] TWA0054 fixed
- [ ] TWA0023 fixed, renamed public members listed (623, 624, 625)
- [ ] TWA0053 fixed (619, 620, 621, 622)
- [x] TWA0054 opt-out removed from `.editorconfig`; TWA0053 line goes in 622, TWA0023 line in 625
- [x] `./bin/dev build` passes

## Depends on

- 609

## Session

- Created: 554d38fc-a47b-4fcf-91e3-0c6eb8a20878 (2026-12-05)
- Implementation: ganda task work, implementer-claude (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 560c67b1-4c0b-469a-b2fb-18f71dcd9c3b, max-turns 500, Done — 2026-12-08T20:06:58Z

## Notes

- why: Steven 2026-12-05, on the 609 block: "2 for now and create a task to go to 1 but at
  least we won't be blocking others."
- The counts are from the task 609 Results section, Repo pin.

## Decisions

### Counts (2026-12-09)

Measured with the three rules at `warning` and
`dotnet build timewarp-nuru.slnx -p:TreatWarningsAsErrors=false`, unique file and line per
source folder (the parsing files compile into three projects, so per-project build
counts are higher):

| Folder | TWA0053 | TWA0023 | TWA0054 |
|---|---|---|---|
| `source/timewarp-nuru-analyzers` | 6,821 | 2,552 | 0 |
| `source/timewarp-nuru` | 6,352 | 436 | 0 |
| `source/timewarp-nuru-parsing` | 714 | 75 | 1 |
| `source/timewarp-nuru-daemon` | 352 | 101 | 0 |
| `source/timewarp-nuru-mcphost` | 295 | 96 | 0 |
| `source/timewarp-nuru-mcp` | 141 | 43 | 0 |
| `source/timewarp-nuru-build` | 107 | 72 | 0 |
| `source/timewarp-nuru-search` | 84 | 50 | 3 |
| **Total** | **14,866** | **3,425** | **4** |

The solution does not include `source/timewarp-nuru-devcli`, `tools/dev-cli`, tests or
samples. The CI multi-mode assembly builds with `RunAnalyzersDuringBuild=false`, so test
files report these rules only when compiled standalone. A scan of region text for task
numbers in parentheses found 7 more TWA0054 sites in standalone test files, fixed here.

### Where XML doc text goes

No project sets `GenerateDocumentationFile`, so the packages ship no XML documentation file
and these comments never reach a consumer's IntelliSense. Deleting them removes no shipped
documentation. Before the TWA0053 code fix deletes a comment:

- what the file or type is for goes in `#region Purpose`;
- a rule, a constraint, or the reason for a non-obvious choice goes in `#region Design`;
- an unresolved question goes in `#region Open Questions`;
- usage text for a public member that `documentation/user/` lacks goes on the matching
  page under `documentation/user/reference/` (TWA002 names a markdown file as the place);
- the rest is deleted.

### Split

One walk cannot carry about 18,300 product diagnostics plus tests and samples, and
TWA0023 has no code fix. Seven follow-up tasks, filed as top-level tasks (not children),
so this card can finish when its pull request merges:

| Task | Scope | Depends on |
|---|---|---|
| 619 | TWA0053 in `timewarp-nuru-analyzers` | 610 |
| 620 | TWA0053 in `timewarp-nuru` | 610 |
| 621 | TWA0053 in parsing, daemon, mcphost, mcp, build, search, DevCli (content included), `tools/dev-cli` | 610 |
| 622 | TWA0053 in tests, samples, benchmarks, runfiles; removes the TWA0053 opt-out | 619, 620, 621 |
| 623 | TWA0023 in `timewarp-nuru-analyzers` | 619 |
| 624 | TWA0023 in the shipped packages; lists renamed public members in the changelog | 620, 621 |
| 625 | TWA0023 in tests, samples, tools; removes the TWA0023 opt-out and the 610 comment | 622, 623, 624 |

Each TWA0023 task waits on the TWA0053 task for the same files, so comment removal and
renames do not collide. The opt-out stays repo-wide until 622 and 625: moving it to
per-folder sections would raise the `analyzer-suppressions` baseline.

`tests/devcli-consumer-check` has no TWA0053 exemption. Its `RepositoryRoot` points at its
own folder so the DevCli content is not owned, as in a consumer's NuGet cache. That stays.

## Results

This change fixes the TWA0054 diagnostics (a task number inside a Purpose, Design or Open
Questions region) and turns TWA0054 back on at its TimeWarp.SourceGenerators beta.21 default
by removing its `.editorconfig` opt-out and its suppression-baseline entry. The four source
sites (lexer and three search endpoints) and seven standalone test files lose their
parenthesised task numbers. repl-40 also gets a const local renamed to `Buffer`, which fixes
an IDE1006 error the file already had when run standalone. TWA0023 and TWA0053 stay off: about 18,300
product diagnostics are split into follow-up tasks 619 to 625, with counts and the
doc-text decision recorded on this card. No public names change in this pull request.

### How to validate

Smoke: `./bin/dev build`.
Expect: build succeeds with no TWA0054 diagnostic; `.editorconfig` has no TWA0054 line.

Smoke: `./bin/dev test` on the seven edited test files below.
Expect: each passes.

Gates run:

- `./bin/dev build`: passed, 0 warnings, 0 errors.
- `./bin/dev test` (one call per batch, files run one at a time):
  - `tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/check-version-07b-endpoint-declared-feeds.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-69-endpoint-constructor-logger-warning.cs`: passed
  - `tests/timewarp-nuru-tests/repl/repl-40-reader-state-desync.cs`: failed on IDE1006 (`const string buffer`, already in the file); fixed (`Buffer`) and rerun: passed, 4/4
  - `tests/timewarp-nuru-tests/repl/repl-41-lowsev-sweep.cs`: passed
  - `tests/timewarp-nuru-tests/repl/repl-48-run-repl-async-stub-message.cs`: passed
  - `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs`: passed (1 skip, existing)
  - `tests/timewarp-nuru-search-tests/search-05-search-query-output.cs`: failed standalone on CS0436 (generated `Mediator` conflicts with `TimeWarp.Nuru.Search`). The change to `search-query.cs` is comment text only, so the failure was already there. The CI assembly sets `<NoWarn>CS0436`; CI runs it.
  - `tests/timewarp-nuru-search-tests/search-06-index-rebuild-path.cs`: same CS0436 standalone failure, already there; CI runs it.
- `./bin/dev deps check`: not run; no package reference changed (only the comment on the
  `TimeWarp.SourceGenerators` pin in `Directory.Packages.props`).

Follow-up: search-05 and search-06 fail standalone on CS0436. That is outside this task;
not filed.

