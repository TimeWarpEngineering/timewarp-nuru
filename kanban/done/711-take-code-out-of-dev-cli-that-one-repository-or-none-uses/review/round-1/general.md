# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e9d8e5152501c71ad2c471d7268186789c080fe9..723b9864162aa720077f80e091d3b385b925dda9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity (migration gap). The new migration entry covers the file move and the pass cache, but not the changed locator API, which has a real consumer. Trigger (produced): timewarp-architecture/master/tools/dev-cli/endpoints/workflow-template-repository.cs:192 and :208 call `DevCliConfigLocator.LocateInRoot(RepoRoot).ConfigPath`. LocateInRoot now returns `string?`, so that repository's dev CLI stops compiling when it moves off 4.0.0-beta.30. Impact: the upgrade fails with a compile error the notes do not explain. The break itself is fine. Fix: add to the 'Next release after 4.0.0-beta.31' section that `Locate` and `LocateInRoot` now return the config path or null, so callers drop `.ConfigPath`, and that DevCliConfigLocation, DevCliConfigSource and Candidates are gone. Mention that `RepoConfigService.LoadAsync` is now static. Do not add a shim. Recurrence: the consumer's compiler catches the break; the note supplies the fix.

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:22

Opportunity (documentation drift). The changelog has no entry for this breaking change, and its [Unreleased] section still advertises what was removed. Trigger: line 21 says DevCli also reads the pilot and legacy paths, line 22 says it falls back to `.timewarp/dev.jsonc`, and line 26 offers `DevAuditTreeStamp.Create()` as the ready-made cache. Impact: a reader of the release notes expects a fallback that no longer exists. A repository with only an old file, such as Roslynk with `.timewarp/dev.jsonc`, silently gets defaults. Fix: add one entry under [Unreleased] 'Removed' (task 711) saying DevCli reads only `.tools/timewarp/dev-cli/dev.jsonc`, that older files must be moved before upgrading, and that DevAuditTreeStamp is gone, with a link to the migration notes. Recurrence: judgment; no existing check found that covers it.

### M3 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:17

Opportunity (documentation drift). Two current documents still describe the removed multi-file lookup. (1) releasing.md:16-18 says dev.jsonc is `.tools/timewarp/dev-cli/dev.jsonc`, else the pilot `.tools/devcli/dev.jsonc`, else the legacy `.timewarp/dev.jsonc`. (2) source/timewarp-nuru-devcli/readme.md:118 says 'If neither file exists', although only one file is read now. Impact: someone following the release guide can put feeds or attestation settings in a path DevCli ignores. Fix: name only the vendor path in releasing.md, and change the readme sentence to 'If the file does not exist'. Recurrence: grep for `.tools/devcli` and `.timewarp/dev.jsonc` outside history when retiring a path.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/content/any/services/repo-config-service.cs:35

Opportunity (deletion). This change removes the only use of the terminal, but RepoConfigService keeps a constructor that takes an ITerminal, null-checks it and discards it. The Design region justifies it as kept 'for callers compiled from existing repository sources'. In the org master worktrees I searched, no DevCli consumer passes a terminal to this constructor directly. The only `new RepoConfigService(testTerminal)` calls are in this repository's release-03-target-attestation.cs and release-04-pipeline.cs. Registrations through `AddSingleton<IRepoConfigService, RepoConfigService>()` work with a parameterless constructor. Impact: every consumer compiles a false dependency, which is the kind of code this task removes. Fix: delete the constructor and its Design line, update the test calls to `new RepoConfigService()`, and note in migration-notes.md that the terminal argument is gone. Recurrence: none needed after deletion.

## Reviewer notes

Reviewed the full diff from the merge base to 723b98641, the task, the implementer's restatement, the recorded Results, and consumers in the org's master worktrees on this machine.

Correctness: the locator resolves the repository or linked-worktree root and returns the vendor file or null. RepoConfigService, PullRequestBuildClassifier and the doctor NuGet check all use the new return type correctly. A malformed file still throws from the service, and still causes a full build with the file named in the classifier. ParseGetPropertyOutput had no production caller, and its tests now assert the TryParse result directly, which is stricter. The Nuru entry list and the named-entry reader moved unchanged into a partial class that tools/dev-cli includes by glob and both test props files include explicitly. The shared release check still has its private entry reader and ReadAssemblyBuildInfo. The runner's Design now says only KeyAsync failures count as no key, which matches the code and is one of the two fixes the task allowed.

Tests: the deleted cases covered behavior that was deliberately removed. New cases show that the retired paths alone give defaults in both readers. Correcting the fixture key to checkVersionConfig makes the no-merge assertions meaningful. I found no weakened check.

Record: the Results and How to validate sections cover the build, eight focused test files, package contents and the audit. I did not run those gates.

Conclusion: no behavior bug. Four suggestions are open: a missing migration note for a real caller, a missing changelog entry, two stale documents, and an unused constructor parameter.
