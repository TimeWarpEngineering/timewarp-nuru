# Round 2 — general
**Date:** 2026-12-08
**Scope reviewed:** the fix delta since round 1: commit `be7c4b36` against `6dcc4a14`, product paths only
(`changelog.md`, `tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs`), plus the
updated `## Results` and `### How to validate` in `task.md`. Commit `fd96ba28` changes only `task.md`.

## Summary

The fix pass touches two product files and no source under `source/`. It adds one changelog entry, one
round-trip test, and the executable bit on the new test file. All three round 1 findings are fixed, and
the delta raises no new finding. Risk is low: nothing that ships in the package changed in this pass.

## Prior findings

### M1 — Severity: suggestion — Status: fixed
- File: changelog.md:11
- Check: `## [Unreleased]` `### Added` now has a **Capabilities** entry ending in `(617)`. Each claim in
  it matches the code read in round 1 and again here:
  - `groups` is `{ path, description }`, one per group with a description, ordered by path:
    `capabilities-groups-emitter.cs:45` orders by prefix.
  - omitted when no group has a description: the emitter returns before writing `Groups` when the
    dictionary is empty (`capabilities-groups-emitter.cs:40-41`), and `Groups` is nullable
    (`capabilities-response.cs:35`).
  - `FilterByGroup` keeps the groups under the filter: `capabilities-response.cs:56,66`.
  - the stripped-path sentence and the two help sentences match `## Results` and the tests
    `Should_key_descriptions_by_the_stripped_prefix_in_a_filtered_edition`,
    `Should_show_group_description_in_root_help`, and `Should_show_group_description_in_group_help`.

### M2 — Severity: suggestion — Status: fixed
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:49
- Check: `Should_roundtrip_groups_and_tolerate_their_absence` deserializes the `--capabilities` output
  through `CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse`, asserts both paths and both
  descriptions, then loads a document with only `name`, `version`, and `endpoints` and asserts `Groups`
  is null. The legacy document carries every `required` member of `CapabilitiesResponse`
  (`capabilities-response.cs:22-26`), so it tests the absent `groups` member and nothing else. The test
  uses `.Map<T>()`, so it is safe in the CI multi-mode assembly. `## Results` records 7/7 passed for the
  file after the fix, and `### How to validate` now says 7/7 and lists the new check.

### M3 — Severity: nit — Status: fixed
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:1
- Check: `git ls-files -s tests/timewarp-nuru-tests/capabilities/` shows `100755` for all ten files,
  including this one.

## Issues

None new on the fix delta.

## Recorded gates

`## Results` has a "Fix pass for review round 1" block: `./bin/dev build` passed, and
`dotnet run --file tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs` passed
7/7. The fix pass changed that test file and `changelog.md` only, so the record covers the delta. This
round ran no build, test, audit, or hook. Commands beyond reading files were read-only git (`diff`,
`show`, `log`, `status`, `ls-files -s`) and `ganda context --json`.
