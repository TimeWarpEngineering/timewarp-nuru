# Round 1 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/readme.md:420
- Description: Caller-facing renames are incomplete in the migration note, and the same readme plus the unreleased changelog still show the old names. A repo that copies those snippets does not compile. Missing from the "most likely to touch" list, and still used by an older section: `PackageFeedsResolution.Feeds` is `ResolvedPackageFeeds` (`check-version-config.cs`), and the adopt snippet at readme.md:510 still passes `.Feeds`. `PackageFeedsResolver.DefaultFeeds` is `DefaultPackageFeeds`. `CheckVersionAbort.FormatAbortReason` is still shown at readme.md:550 as `handler.GitHubPackagesFailure`; that property is `GitHubPackageFeedUnreadableException`. The beta.18 audit section at readme.md:450 still shows `RunAsync(DevAuditContext context, …)` and `context.RepoRoot`; TWA0023 rejects `context` on that parameter (the new note says `devAuditContext`). Property renames that break `.Status` / `.Artifact` / `.Kind` access are also absent: `PackagesArtifactOutcome.Status`/`Artifact` are `PackagesArtifactStatus`/`RunArtifact` (`ci-run-promotion.cs`), and `ReleaseAttestationGuardVerdict.Kind` is `ReleaseAttestationGuardKind` (`release-attestation-guard.cs`). `changelog.md:12` still documents `DevAuditRunner.RunAsync(..., passCache: null, ct)`. The parameter is `devAuditPassCache`, so that named argument does not compile. `dev-audit.md` was updated; the changelog was not.
- Suggestion: Add the missing members to the beta.21 migration note. Update the adopt snippets at readme.md:450, readme.md:510 and readme.md:550, and the `passCache:` example in `changelog.md`, to the new names.
- Source: general
- Disposition notes: fixed. The beta.21 migration note now lists `PackageFeedsResolution.ResolvedPackageFeeds`, `PackageFeedsResolver.DefaultPackageFeeds`, `CheckVersionCommand.Handler.LastCheckVersionOutcome`/`GitHubPackageFeedUnreadableException`, `PackagesArtifactOutcome.PackagesArtifactStatus`/`RunArtifact` and `ReleaseAttestationGuardVerdict.ReleaseAttestationGuardKind`. The beta.18 audit snippet, the adopt snippet (`.ResolvedPackageFeeds`), the `FormatAbortReason` snippet, the readme type-table rows (`LastCheckVersionOutcome`, `devBenchmarkTree`), the benchmark contract paragraph, the `dev-audit.md` check example and the `changelog.md` `RunAsync` example use the new names.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

No screenshots were listed in the review prompt. None were viewed.
