# Round 4 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/migration-notes.md:28
- Description: Caller-facing renames were incomplete in the migration note, and older snippets plus the changelog still showed the old names.
- Suggestion: Add the missing members and update the snippets.
- Source: general
- Disposition notes: fixed in `8da5734c`. Round 3 re-read the note after it moved out of the readme. Round 4 did not reopen it. The delta only changes `ct` to `cancellationToken` in that note.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/readme.md:395
- Description: Caller-facing snippets still declare identifiers TWA0023 rejects. The consumer check renamed `NuruApp app` to `nuruApp` because the stem rule requires the identifier to end with the type name. The same rule rejects `NuruApp app` at readme.md:395, `PullRequestBuildDecision decision` at readme.md:158, and `DevAuditSummary summary` at dev-audit.md:96. The one-call snippet and migration-notes.md:108 pass `ct`; a `CancellationToken` parameter has to end with `CancellationToken`. A repo that pastes these snippets does not compile under the beta.21 pin.
- Suggestion: Use `nuruApp`, `pullRequestBuildDecision`, and `devAuditSummary`, and pass `cancellationToken` instead of `ct`.
- Source: general
- Disposition notes: fixed in `9d1764c0`. Round 4 re-read the delta. readme.md:158 and readme.md:395, dev-audit.md:96, migration-notes.md (the `RunAsync`, `DecideAsync`, and `LookupAsync` lines), and changelog.md now use those names. No remaining `ct`, `NuruApp app`, `PullRequestBuildDecision decision`, or `DevAuditSummary summary` in those files.

## Issues

<!-- No new findings. -->

## Duplicates / conflicts

- Single reviewer. Nothing to collapse. M1 and M2 stay fixed.

## Evidence

No screenshots were listed in the review prompt. None were viewed.
