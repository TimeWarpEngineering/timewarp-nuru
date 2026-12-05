# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/609-dev-cli-shipped-source-files-compile-clean-under` vs merge-base with `master` (`git diff master...HEAD`)

## Summary

The pin move, the repo-wide opt-out of TWA0023, TWA0053 and TWA0054 (named to task 610), and the DevCli content edits match the task. Shipped files no longer have file-level `using` directives. Identifiers that TWA0023 checks were renamed to end with the type stem, extra namespaces are fully qualified, and JSON wire names for `dev.jsonc` and benchmark output are unchanged. `NuruConsoleRouter` uses the analyzer's `[OmitsBaseCall]` on the 16 forwarding overrides. The recorded build, sample, and packed-consumer results cover that work. The migration note and two older readme snippets, plus the unreleased changelog, still tell a caller to use names that this diff removed.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-nuru-devcli/readme.md:420
- Description: Caller-facing renames are incomplete in the migration note, and the same readme plus the unreleased changelog still show the old names. A repo that copies those snippets does not compile. Missing from the "most likely to touch" list, and still used by an older section: `PackageFeedsResolution.Feeds` is `ResolvedPackageFeeds` (`check-version-config.cs`), and the adopt snippet at readme.md:510 still passes `.Feeds`. `PackageFeedsResolver.DefaultFeeds` is `DefaultPackageFeeds`. `CheckVersionAbort.FormatAbortReason` is still shown at readme.md:550 as `handler.GitHubPackagesFailure`; that property is `GitHubPackageFeedUnreadableException`. The beta.18 audit section at readme.md:450 still shows `RunAsync(DevAuditContext context, …)` and `context.RepoRoot`; TWA0023 rejects `context` on that parameter (the new note says `devAuditContext`). Property renames that break `.Status` / `.Artifact` / `.Kind` access are also absent: `PackagesArtifactOutcome.Status`/`Artifact` are `PackagesArtifactStatus`/`RunArtifact` (`ci-run-promotion.cs`), and `ReleaseAttestationGuardVerdict.Kind` is `ReleaseAttestationGuardKind` (`release-attestation-guard.cs`). `changelog.md:12` still documents `DevAuditRunner.RunAsync(..., passCache: null, ct)`. The parameter is `devAuditPassCache`, so that named argument does not compile. `dev-audit.md` was updated; the changelog was not.
- Suggestion: Add the missing members to the beta.21 migration note. Update the adopt snippets at readme.md:450, readme.md:510 and readme.md:550, and the `passCache:` example in `changelog.md`, to the new names.
- Status: open

## Considered and not raised

- `[OmitsBaseCall]` on `NuruConsoleRouter` is the analyzer's attribute for an override that must not call `TextWriter` (a base call would write the text again). Sixteen attributes, sixteen forwarding overrides. The `Encoding` getter is outside TWA0055. Not a silenced check.
- The `.editorconfig` opt-out and the three `suppression-baseline.json` counts are the task 610 deferral the task allows. The baseline counts editorconfig entries, the same shape as the existing `TWA002` entry.
- A scan of Purpose/Design/Open Questions text in `content/any/` against the beta.21 dating matcher (`CommentDating` in `TimeWarp.SourceGenerators` 1.0.0-beta.21) found no TWA0054 match. `CommentRegionAnalyzer` does not analyze files under the NuGet package root, so the packed-consumer run cannot observe TWA0054; the source itself does not match the rule. TWA0023 and TW0007 do analyze package content. The recorded consumer check covers those two.
- XML doc comments outside those regions would be TWA0053 if the files were compiled as owned source. Package content is unowned, so a consumer of the pack does not see them. The task's consumer proof names TWA0023, TW0007 and TWA0054, and task 610 owns turning TWA0053 back on for this repo. Not filed.
- The implementer restatement matches the task requirements and the Resume note (pin, content clean, three-rule opt-out, no release). No misread.
