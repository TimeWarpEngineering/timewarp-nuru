# Release 4.0.0-beta.20

## Goal (implementer restatement)

Prepare the 4.0.0-beta.20 version bump PR so the launcher can cut the release from master
after merge. The walk changes only `<Version>` in `source/Directory.Build.props` from
4.0.0-beta.19 to 4.0.0-beta.20. Shipped work (609, 607) is already on master.

Acceptance:
- `source/Directory.Build.props` `<Version>` reads 4.0.0-beta.20; no other product file changes.
- `./bin/dev build` passes.
- The walk does not run `dev release`, tag, or touch the proof pin in `Directory.Packages.props`
  (beta.20 is not on nuget.org until the release runs).

## Description

Cut TimeWarp.Nuru 4.0.0-beta.20 from master. timewarp-ganda task 787 waits for this
release: `TimeWarp.Nuru.DevCli` 4.0.0-beta.19 does not compile in a consumer that uses
`TimeWarp.SourceGenerators` 1.0.0-beta.21.

Ships:
- 609 the DevCli shipped source files compile clean under `TimeWarp.SourceGenerators`
  1.0.0-beta.21 (no TWA0023, TW0007 or TWA0054), and this repo's pin moves to that version
- 607 CI: the `changes`, `green-key` and `stage` jobs run on a different runner

## Walk scope

The walk does one thing: change `<Version>` to `4.0.0-beta.20` in
`source/Directory.Build.props`, and nothing else. Make no hand commits on the branch after
the bump commit. The walk does not run `dev release`; the launcher cuts the release from
master after the merge.

## Checklist

- [x] Bump `<Version>` to 4.0.0-beta.20 in `source/Directory.Build.props`
- [x] PR merged, master CI green
- [x] `dev release --dry-run` then `dev release`
- [x] release:published run green; all packages on nuget.org
- [x] `skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.20`; summary pasted on the release

## Session

- Created: 554d38fc-a47b-4fcf-91e3-0c6eb8a20878 (2026-12-05)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session badbb9a8-cbb3-4f5c-9f9c-ae064b5a7794, max-turns 500, Done — 2026-12-05T02:35:15Z
- Review oracle: grok, general, effort 1, session 092341d4-fdab-4084-aeb0-685360ec983b, turn cap 80, round 1 — 2026-12-05. Open finding M1.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 092341d4-fdab-4084-aeb0-685360ec983b, max-turns 80, artifacts general.md, merged.md — 2026-12-05T02:39:20Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 200a4185-f131-4475-a06d-47e0a9dc7d6a, max-turns 500, Done — 2026-12-05T02:41:21Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 16a8437b-b2ad-4db8-85f9-153503f8d350, max-turns 80, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-12-05. Disposition clean. M1 fixed. No new findings.

## Review

- Round 1: Blocked — open M1
- Fix pass (implement-fix-2): M1 fixed — merged `origin/master` into the branch, kept the folder card, removed the flat card.
- Round 2: Done
## Notes

Consumer change: 609 renamed DevCli members a consuming repo can call (audit and benchmark
interface parameters, `RepoConfig` and `PackageFeedLookup` properties, the attestation mode
constants). The DevCli migration notes list them, with the global usings a consumer must
supply.

why: Steven 2026-12-05 "cut the DevCli release"

Review round 1 (effort 1, general) is under `review/round-1/merged.md`. One open bug: the branch does not merge with `master` (rename/delete on the flat kanban card). The version bump itself matches the walk scope. No disposition yet.

## Results

Bumps the TimeWarp.Nuru package version to 4.0.0-beta.20 in `source/Directory.Build.props`.
This release ships 609 (the DevCli shipped source files compile clean under
`TimeWarp.SourceGenerators` 1.0.0-beta.21, which timewarp-ganda task 787 waits for) and 607
(CI `changes`, `green-key` and `stage` jobs moved runners); both are already merged on master.
No other product file changes. The published-package proof pin (`TimeWarp.Nuru` 4.0.0-beta.19
in `Directory.Packages.props`) stays until beta.20 is on nuget.org. The launcher runs
`dev release` from master after merge.

Gates:
- `./bin/dev build`: succeeded, 0 warnings, 0 errors.
- Tests: none run on this pass. The change edits only the package `<Version>` property; no test
  file covers that value. CI runs the full suite on the PR.
- `./bin/dev deps check`: not run; no package reference changed.

Fix pass (review round 1 M1): merged `origin/master` (`8231a440`) into the branch and resolved
the rename/delete on the kanban card by keeping `kanban/in-progress/612-release-4-0-0-beta-20/task.md`
and removing the flat `kanban/in-progress/612-release-4-0-0-beta-20.md`. No product file changed.
- `git merge-tree --write-tree --name-only HEAD origin/master`: exit 0, no conflict.
- `./bin/dev build`: succeeded, 0 warnings, 0 errors.

### How to validate

- Smoke: `grep -n '<Version>' source/Directory.Build.props`
- Expect: `<Version>4.0.0-beta.20</Version>`
- Smoke: `./bin/dev build`
- Expect: build succeeds with 0 warnings and 0 errors; packed artifacts carry 4.0.0-beta.20.
- Smoke: `git fetch origin master && git merge-tree --write-tree --name-only HEAD origin/master`
- Expect: exit 0, no `CONFLICT` line; `kanban/in-progress/612-release-4-0-0-beta-20.md` does not exist and `kanban/in-progress/612-release-4-0-0-beta-20/task.md` does.

### Review disposition

- Rounds: 2. Roster: general. Effort: 1.
- Counts (round 2 ledger): bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0.
- Disposition: clean (`review/disposition.md`). M1, the rename/delete on the flat kanban card, is fixed in `a8194def`. Round 2 raised no new findings. The goal restatement matches the walk scope.
- Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Release result

2026-12-05: `v4.0.0-beta.20` tagged at c3ddf49 (master CI run 47470464466). Publish run
47471489440 pushed six packages to nuget.org. The consumer check passed 40 of 40 and its
summary is on the GitHub Release. Its first two runs failed one step,
`dotnet tool install TimeWarp.Nuru.Search`, because the nuget.org registration index listed
that package a few minutes after the flat-container index did.
