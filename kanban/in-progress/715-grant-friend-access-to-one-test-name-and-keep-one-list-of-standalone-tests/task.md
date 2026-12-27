# Grant friend access to one test name, and keep one list of standalone tests

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 699
- 700

## Checklist

- [ ] **RR-package-10:** Shipped assemblies name 374 test programs as friends.
- [ ] **RR-surface-11:** A test file can be taken out of one CI phase and forgotten in the other.

## What to do

- Give all test runfiles one assembly name, grant that name, and delete the generated lists and their script.
- Let the standalone runner read the props file. Only the three files that run in both phases stay in its own list.

## Findings

### RR-package-10

- **Where:** `source/timewarp-nuru/internals-visible-to.g.cs`; `source/timewarp-nuru-parsing/internals-visible-to.g.cs`;
`source/timewarp-nuru-mcp/internals-visible-to.g.cs`; `runfiles/generate-internals-visible-to.cs:25-33`
- **Fix:** set one `AssemblyName` for all test runfiles in `tests/Directory.Build.props`, and grant that name. Delete the script and
  the three files. **Checked** on two small runfiles: both ran under one shared name. `devcli-consumer-check` keeps its own name,
  and so has no grant, as the script's Design region requires.

### RR-surface-11

- **Where:** `tests/ci-tests/Directory.Build.props:63-188`; `tests/ci-standalone/run-standalone-tests.cs:50-108`; `:14-33`
- **Fix:** let the runner read the list from the props file. Keep only the three files that run in both phases as extra entries.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T62 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
