# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/content/any/services/check-version-config.cs:66
- Description: Violation. Feed, package, and attestation messages named `.timewarp/dev.jsonc` as the file that was read, so an operator edited the legacy file while DevCli read `.tools/devcli/dev.jsonc`.
- Suggestion: Say `dev.jsonc`, or the selected relative path, and reject the legacy path in the feeds-error test.
- Source: general
- Disposition notes: Fixed in `f5c834bd`. `PackageFeedsResolver` empty and unknown feed errors, the `dev release` no-packages error (`release-command.guards.cs:122`), the `dev workflow --attestation` description (`workflow-command.cs:71`), and the warn advisory (`workflow-command.verification.cs:164`) now say `dev.jsonc`. Design and Purpose comments in `check-version-command.cs`, `check-version-config.cs`, `attestation-config.cs`, and `release-attestation-guard.cs` no longer say the file is only the legacy path. `check-version-09b-declared-feed-lookup.cs` asserts the unknown and empty feeds errors do not contain `.timewarp/dev.jsonc`, and the existing positive assertions stay. Recorded fix-pass results: `./bin/dev build` passed, that test PASS 10/10, `./bin/dev self-install` succeeded, `ganda repo audit --fix` 46 passed, 0 failed. Gates were not re-run in this review.

### M2 — Severity: suggestion — Status: fixed
- File: documentation/developer/guides/releasing.md:68
- Description: Opportunity. The release guide described current behavior as reading only `.timewarp/dev.jsonc`.
- Suggestion: Point the current-behavior sentences at the discovery rule. Leave historical migration notes unchanged.
- Source: general
- Disposition notes: Fixed in `f5c834bd`. Overview defines `dev.jsonc` as `.tools/devcli/dev.jsonc`, else the legacy `.timewarp/dev.jsonc`, and links `source/timewarp-nuru-devcli/dev-config.md`. The publish-state, `dev release` attestation, promotion-pipeline attestation, and `checkVersionConfig.feeds` sentences use that name. The relative link resolves from `documentation/developer/guides/`. Migration notes were not rewritten.

## Duplicates / conflicts

- One reviewer. No new findings. Prior M1 and M2 carried forward as fixed.

## Evidence

No screenshots were listed in the review prompt or under this task's `evidence/` directory. None were viewed.
