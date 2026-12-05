# Round 3 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/609-dev-cli-shipped-source-files-compile-clean-under` vs merge-base `d7416f1d`, and the post-round-2 delta (`e368401a`, `4d1c006e`, `d82ed775`)

## Summary

The pin, the content renames, the editorconfig opt-out for the rest of the repo, and the consumer-check fix match the task and the implementer restatement. No misread. M1 stays fixed after the migration notes moved to `migration-notes.md`: the renamed members are still named, and the readme links (`#requirements`, `#benchmark-contract-dev-benchmark`, `#the-one-call`) still point at headings. The consumer check points `RepositoryRoot` at its own folder. Decompiling `SourceFileOwnership` in TimeWarp.SourceGenerators 1.0.0-beta.21 shows that is the same "not owned" rule a NuGet-cache file gets, and that TWA0023 and TW0007 do not use it. The recorded `dotnet build` of that project, including the TW0007 negative check, covers that change. The audit commit's hook and package-pin edits are the audit baseline; the later recorded `./bin/dev build` includes them.

The remaining hole is the copy-paste snippets. The consumer check had to rename `NuruApp app` to `nuruApp`, and the docs a consumer copies still declare `app`, `decision`, and `summary`.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-nuru-devcli/readme.md:395
- Description: Caller-facing snippets still declare identifiers TWA0023 rejects. `TypeStemIdentifierAnalyzer` in 1.0.0-beta.21 reports a local whose name does not end with the type name (`EndsWith`, ordinal ignore case). String and bool are skipped; `NuruApp`, `PullRequestBuildDecision`, and `DevAuditSummary` are not. Implicit interface implementations are skipped, which is why `DevAuditTreeStamp.KeyAsync(DevAuditContext context, …)` and the benchmark `PrepareAsync(DevBenchmarkTree tree, …)` still compile. A local in a snippet is not skipped. Three snippets a consumer pastes fail the same way the consumer check's `app` failed before `d82ed775`: `NuruApp app` and `await app.RunAsync` at readme.md:395, `PullRequestBuildDecision decision` at readme.md:158, and `DevAuditSummary summary` at dev-audit.md:96. The one-call snippet and migration-notes.md:108 also pass `ct`. A `CancellationToken` parameter has to end with `CancellationToken`, so a reader who declares `ct` to match the snippet does not compile either. Checked with `dnx ilspycmd --disable-updatecheck -t TimeWarp.SourceGenerators.TypeStemIdentifierAnalyzer` and `-t TimeWarp.SourceGenerators.SourceFileOwnership` on `~/.nuget/packages/timewarp.sourcegenerators/1.0.0-beta.21/analyzers/dotnet/cs/timewarp-source-generators.dll` (reason: confirm the stem rule and that the RepositoryRoot override does not also silence TWA0023).
- Suggestion: In those snippets, use `nuruApp`, `pullRequestBuildDecision`, and `devAuditSummary`, and pass `cancellationToken` instead of `ct`.
- Status: open
