# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-nuru-devcli/content/any/services/check-version-config.cs:66
- Description: Violation. Feed, package, and attestation messages still name `.timewarp/dev.jsonc` as the file that was read. Trigger: tools-only `.tools/devcli/dev.jsonc` with an empty or unknown `checkVersionConfig.feeds`, or with no packages and no packable projects, or an attestation advisory while the mode was read from the tools file. The same lie appears when both files exist and differ and only the tools file has the bad value. `PackageFeedsResolver.Resolve` returns `checkVersionConfig.feeds in .timewarp/dev.jsonc ...` (`check-version-config.cs:66` and `:90`). `release-command.guards.cs:122` says to set `checkVersionConfig.packages` in `.timewarp/dev.jsonc`. `workflow-command.cs:71` and `workflow-command.verification.cs:164` place `attestation.mode` in that legacy path. Impact: the operator edits or creates the legacy file, which is ignored while the tools file exists, so the gate keeps failing. The locator warning and the classifier's unreadable-file message already name the selected file. `check-version-command.cs:133` already says `Use --package or checkVersionConfig.packages.` with no directory.
- Suggestion: Stop naming `.timewarp/dev.jsonc` as the only config file in those four strings. Say `dev.jsonc`, or the selected relative path. Update the Design sentence at `check-version-command.cs:13` so it does not state the override comes only from the legacy path. Recurrence: extend `tests/timewarp-nuru-tests/devcli/check-version-09b-declared-feed-lookup.cs` so an unknown or empty feeds error does not contain `.timewarp/dev.jsonc`.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: documentation/developer/guides/releasing.md:68
- Description: Opportunity. Documentation drift against the locator Design region and `dev-config.md`. Current release behavior is still described as reading only `.timewarp/dev.jsonc`: publish-state packages (`releasing.md:68`), `dev release` attestation mode (`:113`), promotion-pipeline attestation mode (`:181`), and `checkVersionConfig.feeds` (`:293`). Impact: after the pilot moves the file, the guide sends the operator to the legacy path that DevCli no longer reads.
- Suggestion: Point those sentences at the discovery rule in `source/timewarp-nuru-devcli/dev-config.md` (`.tools/devcli/dev.jsonc`, else `.timewarp/dev.jsonc`). Leave migration-note sentences that describe older releases unchanged.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. No overlaps.

## Evidence

No screenshots were listed in the review prompt or under this task's `evidence/` directory. None were viewed.
