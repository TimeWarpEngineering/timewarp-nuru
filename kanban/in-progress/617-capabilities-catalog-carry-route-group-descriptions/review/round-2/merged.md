# Round 2 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Goal check

Unchanged from round 1. The implementation matches `## Goal (implementer restatement)` and the original
card, and the restatement is not a misread, so `## Learnings` gets no entry. The fix pass added no
behavior: it changed `changelog.md` and one test file.

## Recorded gates

The "Fix pass for review round 1" block in `## Results` records `./bin/dev build` passing and the
changed test file passing 7/7. `### How to validate` is updated to 7/7 and names the new check. That
record covers the delta. The reviewer ran no build, test, audit, or hook.

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: changelog.md:11
- Description: `changelog.md` `## [Unreleased]` had no entry for this change.
- Suggestion: Add one `### Added` **Capabilities** entry, ending with `(617)`.
- Source: general
- Disposition notes: Fixed in `be7c4b36`. The entry is there and each claim in it matches the code
  (`capabilities-groups-emitter.cs:40-45`, `capabilities-response.cs:35,56,66`) and the tests.

### M2 — Severity: suggestion — Status: fixed
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:49
- Description: No test deserialized a document with `groups` into `CapabilitiesResponse` through
  `CapabilitiesJsonSerializerContext`.
- Suggestion: Add a round-trip test that also loads a document with no `groups` member.
- Source: general
- Disposition notes: Fixed in `be7c4b36`. `Should_roundtrip_groups_and_tolerate_their_absence` does
  both. `## Results` records 7/7 passed.

### M3 — Severity: nit — Status: fixed
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:1
- Description: The new test file was mode `100644`; its siblings are `100755`.
- Suggestion: `chmod +x` the file and commit the mode change.
- Source: general
- Disposition notes: Fixed in `be7c4b36`. `git ls-files -s` shows `100755`.

No new finding in round 2.

## Duplicates / conflicts

- One reviewer, so nothing to collapse.

## Evidence

The prompt listed no screenshots under `evidence/`, and the task kitchen has no `evidence/` folder.
None were viewed. The change has no page: its output is `--capabilities` JSON and terminal help text,
which the tests in `capabilities-10-group-descriptions.cs` assert.
