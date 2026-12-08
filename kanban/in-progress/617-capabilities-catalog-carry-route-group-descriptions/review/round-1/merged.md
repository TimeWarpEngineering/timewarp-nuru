# Round 1 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Goal check

The implementation matches `## Goal (implementer restatement)` and the original card. The restatement
is not a misread. It corrects one premise of the card: the card says the generator already parsed the
group description at `endpoint-extractor.groups.cs:238,263`, and at the merge base those lines read
`[GroupOption]`'s `Description`. The restatement also covers `<group> --help`, which the card's help
checklist item did not name. That fits the card's "use the group description in generated help".
No `## Learnings` entry is needed.

The version-bump checklist item is satisfied with no further bump: `source/Directory.Build.props` is
`4.0.0-beta.22`, and `git ls-remote --tags origin 'v4.0.0-beta.2*'` shows `beta.21` as the newest tag.

## Recorded gates

`## Results` records `./bin/dev build` passing and 13 test files run one at a time, including the new
and edited files and the capabilities, group-filtering, and help suites. That record covers the change.
The reviewer ran no build, test, audit, or hook. The only commands beyond reading were read-only git
(`diff`, `show`, `log`, `ls-files -s`, `ls-remote --tags`).

## Issues

### M1 — Severity: suggestion — Status: open
- File: changelog.md:8
- Description: `changelog.md` `## [Unreleased]` has no entry for this change. It adds a public type
  (`GroupCapability`), a public property (`CapabilitiesResponse.Groups`), a `groups` member in the
  `--capabilities` document, and a new line in `--help` and `<group> --help` for any app that already
  sets a group `Description`. Every earlier additive catalog member has an entry there (508-002,
  508-004, 508-005, 508-015).
- Suggestion: Add one `### Added` **Capabilities** entry under `## [Unreleased]`: the `groups` array
  and its `{ path, description }` shape, `CapabilitiesResponse.Groups` and `GroupCapability`, omitted
  when no group has a description, `FilterByGroup` keeps the groups under the filter, root help and
  group help print the description, and root help prints it only for a group with a route directly in
  it. End with `(617)`.
- Source: general
- Disposition notes: Fixed: `### Added` **Capabilities** entry under `## [Unreleased]` (617).

### M2 — Severity: suggestion — Status: open
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:35
- Description: No test deserializes a document that has `groups` into `CapabilitiesResponse` through
  `CapabilitiesJsonSerializerContext`. That is the path the stated consumer (timewarp-ganda task 813)
  uses. The earlier additive members have such tests (`Should_roundtrip_invocation`,
  `Should_load_capabilities_document_that_omits_invocation`,
  `Should_roundtrip_return_type_and_tolerate_its_absence`).
- Suggestion: Add one test to `capabilities-10-group-descriptions.cs` that deserializes the
  `--capabilities` output with `CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse` and
  asserts the two group paths and descriptions, and that a document with no `groups` member loads with
  `Groups` null. Record the new pass count in `## Results`.
- Source: general
- Disposition notes: Fixed: `Should_roundtrip_groups_and_tolerate_their_absence` added; 7/7 pass.

### M3 — Severity: nit — Status: open
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:1
- Description: The new test file is mode `100644`. It has a `#!/usr/bin/env -S dotnet --` shebang, and
  the other nine files in the directory are `100755`. Running it directly fails with permission denied.
- Suggestion: `chmod +x` the file and commit the mode change.
- Source: general
- Disposition notes: Fixed: mode is now `100755`.

## Duplicates / conflicts

- One reviewer, so nothing to collapse.

## Evidence

The prompt listed no screenshots under `evidence/`, and the task kitchen has no `evidence/` folder.
None were viewed. The change has no page: its output is `--capabilities` JSON and terminal help text,
which the tests in `capabilities-10-group-descriptions.cs` assert.
