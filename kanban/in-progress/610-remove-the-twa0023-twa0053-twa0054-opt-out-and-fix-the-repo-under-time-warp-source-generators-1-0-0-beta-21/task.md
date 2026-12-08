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

## Checklist

- [ ] Count the errors per rule and per project with the opt-out removed
- [ ] Decide where public API documentation goes once XML doc comments are gone
- [ ] Decide whether to split into child tasks
- [ ] TWA0054 fixed
- [ ] TWA0023 fixed, renamed public members listed
- [ ] TWA0053 fixed
- [ ] Opt-out removed from `.editorconfig`
- [ ] `./bin/dev build` passes and the CI tests pass

## Depends on

- 609

## Session

- Created: 554d38fc-a47b-4fcf-91e3-0c6eb8a20878 (2026-12-05)

## Notes

- why: Steven 2026-12-05, on the 609 block: "2 for now and create a task to go to 1 but at
  least we won't be blocking others."
- The counts are from the task 609 Results section, Repo pin.
