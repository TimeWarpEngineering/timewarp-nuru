# Round 2 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/readme.md:420
- Description: Caller-facing renames were incomplete in the migration note, and older snippets plus the changelog still showed the old names.
- Suggestion: Add the missing members and update the snippets.
- Source: general
- Disposition notes: fixed in `8da5734c`. Round 2 re-read the delta against the shipped types. The migration note, the beta.18 audit snippet, the feed adopt snippet (`CheckVersionConfig.Feeds` into `Resolve`, then `.ResolvedPackageFeeds`), the `FormatAbortReason` snippet, the type-table row, the benchmark `PrepareAsync` paragraph, `dev-audit.md`, and `changelog.md` (`devAuditPassCache:`) use the new names. Those names match `check-version-config.cs`, `check-version-command.cs`, `check-version-outcome.cs`, `package-feed-lookup.cs`, `ci-run-promotion.cs`, `release-attestation-guard.cs`, `dev-audit-check.cs`, `dev-audit-context.cs`, `dev-audit-runner.cs`, and `dev-benchmark.cs`.

## Issues

<!-- No new findings. -->

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

No screenshots were listed in the review prompt. None were viewed.
