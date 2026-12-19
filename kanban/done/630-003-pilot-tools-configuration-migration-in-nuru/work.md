# Work: 630-003 Pilot .tools configuration migration in Nuru

## Goal (implementer restatement)

Pilot the opt-in migration in Nuru once a usable DevCli version with task 630-002 support and a compatible Ganda version are available (Flow 265, Ganda 878 and 879; Ganda 880 if hooks move). Feed observed outcomes into Flow rollout task 266.

- Record current tool versions, tracked paths, effective configuration, audit baseline comparisons, and a rollback procedure.
- Migrate only resources with compatible consumers across local and CI workflows.
- Move supported DevCli and Ganda configuration and applicable audit baselines to the agreed tool namespaces.
- Verify baseline comparisons preserve inherited entries and ratchets.
- Keep ecosystem-managed paths, shared instructions, and `tools/` source where they are.
- Move hooks only if the optional migration can preserve existing `core.hooksPath` and trust behavior.
- Verify clean and linked worktrees, build and test, local and hosted audit, and CI and green-key decisions for config, executable resources, and documentation changes.
- Verify attestation parity and avoid a blanket `.tools/**` exclusion.
- Exercise rollback against the original paths and tool versions in a scratch worktree.
- Record the files and settings restored, test evidence, and rollout constraints.

## Results

Nuru now keeps its DevCli config and its Ganda audit baselines in the shared `.tools` layout (ADR-0015, Flow 265). A pure `git mv` with unchanged bytes moved `.timewarp/dev.jsonc` to `.tools/devcli/dev.jsonc`, and `.timewarp/line-cap-baseline.json` and `.timewarp/suppression-baseline.json` to `.tools/ganda/audit/`. No legacy copy is kept, because every consumer of these files reads `.tools`: DevCli is compiled from this repo's own source (4.0.0-beta.25, which has 630-002), CI runs `tools/dev-cli/dev.cs` from source, and the installed `ganda` (1.0.0-beta.40, commit 8b374b1a) contains Ganda 878, 879 and 880. Nuru has no `ganda.jsonc`, so no Ganda config moved. The hooks stay in `.githooks/` (see Notes). The `workflow.yml` comments and the DevCli migration note now name `.tools/devcli/dev.jsonc`. `green-key-01-rules.cs` now pins `.tools/` config, baseline and hook paths, and the legacy `.timewarp/` and `.githooks/` paths, as green-key code inputs, so no blanket `.tools/**` exclusion can creep in. The pilot record, the discovery matrix, the audit and ratchet runs and the rollback exercise are in `report/`. The pilot passed every gate the ADR names that can run before the PR. Push and pull-request CI, the hosted audit and attestation run in the walk's later steps.

### How to validate

Smoke:
- `git diff --name-status -M origin/master HEAD -- .timewarp .tools` shows three `R100` renames and nothing else.
- `ganda repo audit` in this worktree: `analyzer-suppressions` (285, none above the baseline), `source-file-line-cap` and `workflow-packages-read` pass.
- Add `#pragma warning disable CA1822` to any source file and run `ganda repo audit`: `analyzer-suppressions` fails and names `.tools/ganda/audit/suppression-baseline.json`. Revert.
- `report/matrix.sh` and `report/classify.sh` rerun the config matrix from any checkout: `DEV=<built dev binary> bash report/matrix.sh <checkout> <subdir> <base> <head>`, where head adds a non-markdown `.claude/` file. `DEV` defaults to `<checkout>/bin/dev`. The script touches only the two `dev.jsonc` files and restores them on exit, also after Ctrl-C. One run per checkout: the backup directory `<git-dir>/matrix-630-003-backup` is the lock. Its `complete` marker is written only after both copies are saved and compared, before any config changes; a directory without it is an incomplete backup and must be removed, not restored.
- `bash report/matrix-check.sh <checkout>` clones the checkout to a temporary directory and checks the matrix: a normal run, a failed backup, a failed restore, overlapping runs and a backup cut off by SIGKILL, TERM just before the backup's `complete` marker and TERM after the config changed. Expect 31 `PASS` lines and exit 0.

Expect:
- New-only, legacy-only and identical copies skip the build for a `.claude/pilot.txt` change (config read). Differing copies use `.tools` and warn with both paths. Absent config builds (defaults). A malformed `.tools` file builds, names that file, and does not fall back to a valid legacy file. Same results in a clean clone and in a linked worktree invoked from `source/timewarp-nuru` ([report/config-matrix.txt](report/config-matrix.txt)).
- Pull request decisions match pre-move: kanban-only skips, `readme.md` builds, `source/` builds, a `.claude/` non-markdown file skips. The move itself builds (`.timewarp/dev.jsonc` is a build path).

Gates (run on this tree):
- `./bin/dev build`: passed, 0 errors (log `/tmp/630-003/build.log`).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs`: PASS, 15/15 (new `Tool_config_baselines_and_hooks_stay_code_inputs_in_both_layouts`; `Workflow_skips_stages_and_republishes_carried_packages` still passes after the `workflow.yml` comment edit). Standalone runfile (`#if !JARIBU_MULTI`).
- Fix pass (review round 1 M1, M2), on this tree: `./bin/dev build` passed, 0 warnings, 0 errors (log `/tmp/630-003-fix/build.log`). No test file added or edited; the change is two shell scripts under `report/`, checked by the scratch runs below.
- Fix pass 2 (review round 2 M3, M4), on this tree: `./bin/dev build` passed, 0 warnings, 0 errors (log `/tmp/630-003-fix3/build.log`). No test file added or edited; the change is `report/matrix.sh` and the new scratch check `report/matrix-check.sh`.
- Fix pass 2: `bash report/matrix-check.sh <this worktree>`: exit 0, 16/16 PASS. The same check run against the round-2 `matrix.sh`: exit 1, 11 FAIL (a failed backup deleted `.tools/devcli/dev.jsonc`).
- Fix pass 2: `ganda repo audit --fix`: pass, 45 passed, 0 failed, 1 warning (`task-live-dead-end`, store read failed; not this change). `--fix` changed nothing.
- Fix pass 3 (review round 3 M5), on this tree: `./bin/dev build` passed, 0 warnings, 0 errors (log `/tmp/630-003-fix4/build.log`). No test file added or edited; the change is `report/matrix.sh` and `report/matrix-check.sh`.
- Fix pass 3: `bash report/matrix-check.sh <this worktree>`: exit 0, 25/25 PASS (log `/tmp/630-003-fix4/check.log`). The same check run against the round-3 `matrix.sh`: exit 1, 2 FAIL (`3 backup has its complete marker`, `5 the next run refuses`: the round-3 refusal told the operator to restore the partial backup).
- Fix pass 3: `ganda repo audit --fix`: pass, 45 passed, 0 failed, 1 warning (`task-live-dead-end`, store read failed; not this change). `--fix` changed nothing.
- Fix pass 4 (review round 4 M6), on this tree: `./bin/dev build` passed, 0 warnings, 0 errors (log `/tmp/630-003-fix5/build.log`). No test file added or edited; the change is `report/matrix.sh` and `report/matrix-check.sh`.
- Fix pass 4: `bash report/matrix-check.sh <this worktree>`: exit 0, 31/31 PASS (log `/tmp/630-003-fix5/check.log`). Check 7's run printed only its first row, so its TERM landed after the config changed.
- Fix pass 4: `ganda repo audit --fix`: pass, 45 passed, 0 failed, 1 warning (`task-live-dead-end`, store read failed; not this change). `--fix` changed nothing.
- Fix pass: `ganda repo audit --fix`: pass, 45 passed, 0 failed, 1 warning (`task-live-dead-end`, store read failed; not this change). `--fix` changed nothing.
- `ganda repo audit --fix`: pass, 45 passed, 0 failed, 1 warning (`task-live-dead-end`: one live task not judged, store read failed; not this change). `--fix` changed nothing.

Evidence (`report/`):
- [report/pre-move-record.txt](report/pre-move-record.txt): tool versions, tracked paths with blob ids, `core.hooksPath`, origin's tree.
- [report/pre-audit.txt](report/pre-audit.txt), [report/post-move-audit.txt](report/post-move-audit.txt): before and after the pure move (44 and 45 pass; the only difference is `dev-audit`, which now runs because `.tools/` is a build path).
- [report/ratchet-audit.txt](report/ratchet-audit.txt): a raised suppression and a raised line count each fail after the move.
- [report/rollback-audit.txt](report/rollback-audit.txt): rollback in a scratch clone.
- [report/config-matrix.txt](report/config-matrix.txt), [report/matrix.sh](report/matrix.sh), [report/classify.sh](report/classify.sh), [report/matrix-check.sh](report/matrix-check.sh).

### Fix pass: review round 1

- M1 fixed. `matrix.sh` runs `bash "<its own dir>/classify.sh"`, not a `/tmp` copy. `classify.sh` takes the DevCli binary from `DEV`, else `<repo>/bin/dev`, and exits 2 with a message when neither is an executable. It returns the DevCli exit code: the old `exit=$?` reported `grep`'s status. `matrix.sh` exits 1 when any classifier run fails and names the failing row.
- M2 fixed. `matrix.sh` no longer deletes `.timewarp` or `.tools/devcli`. It saves `.tools/devcli/dev.jsonc` and `.timewarp/dev.jsonc`, removes and writes only those two files, and an exit trap restores both (INT and TERM exit through it). Directories it created are removed only when empty.
- Verified in a fresh `git clone` of this branch (`/tmp/630-003-fix/clone`), scripts run from the clone's own `report/` with `DEV=<this worktree>/bin/dev`, base = branch head, head = base plus `.claude/pilot.txt`. Unrelated files `.timewarp/signals/keep`, `.timewarp/local.json` and `.tools/devcli/keep.txt` were added first, and a `sha1sum` of every file under `.timewarp` and `.tools` was compared before and after each run:
  - Full run from the root: exit 0, all seven rows match `report/config-matrix.txt`, files identical.
  - Full run in a linked worktree from `source/timewarp-nuru`: exit 0, same seven decisions, files identical.
  - Full run in a legacy-layout linked worktree (b03243e9, no `.tools/`): exit 0, `.timewarp` files identical, and the `.tools/` the run created is gone.
  - SIGINT and SIGTERM to the process group mid-run (after 3 rows): exit 130 and 143, files identical.
  - `DEV=/nonexistent` and a `DEV` that exits 7: matrix exit 1, row named, files identical.
- Limit (closed by fix pass 2, M4): a second run started while the first had its scratch files in place saved those as the originals. This happened in a botched first interrupt test.

### Fix pass: review round 2

- M3 fixed. The backup is no longer a `mktemp` directory under `/tmp`. `matrix.sh` creates `<git-dir>/matrix-630-003-backup` with one checked `mkdir`, copies each config file there and compares the copy with `cmp`. When either step fails it removes that directory, changes nothing and exits 2. The restore trap is installed only after both copies are saved. The restore writes each saved copy back without deleting the file first and checks it with `cmp`. It removes a file only when no copy was saved, because that file did not exist before the run. When any write fails, the restore keeps the backup directory, prints where each copy goes, and exits 1. It removes the backup only after both files are restored.
- M4 fixed. That same `mkdir` is the per-checkout lock: `--absolute-git-dir` is per linked worktree, and `mkdir` is atomic. A second run refuses with exit 2 while the directory exists, before it reads or changes any config. It also refuses after a failed restore or a SIGKILL, when the directory still holds the originals. The message says to restore from it, then remove it.
- `report/matrix-check.sh` is the scratch check. It clones the checkout to a `mktemp` directory, commits `.claude/pilot.txt` as head, and gives the clone a differing legacy `.timewarp/dev.jsonc` beside `.tools/devcli/dev.jsonc`. Then it checks:
  1. A normal run exits 0, both files are unchanged, and no backup is left.
  2. With an unreadable `.tools/devcli/dev.jsonc`, the backup fails: exit 2, the files are unchanged, and no backup is left.
  3. A DevCli stub makes the file and its directory read-only, so the restore fails: exit 1, the backup holds both original files byte for byte, and the message names the backup. A second run refuses with exit 2. Copying the backup back restores the originals.
  4. Overlapping runs, the first using a DevCli wrapper that sleeps 2 s: the second run exits 2 with the "another matrix run is active" message, the first exits 0, and both files are unchanged.

### Fix pass: review round 3

- M5 fixed. After both copies are saved and compared, `matrix.sh` writes the marker `<git-dir>/matrix-630-003-backup/complete`, and it changes no config before that marker exists. A failed marker write is a backup failure: exit 2, nothing changed, directory removed. When the lock directory already exists, the refusal now depends on the marker. With it, the message says to restore from the directory, then remove it. Without it, the message says another run is saving or an earlier run was killed while saving, that the backup is incomplete and the two config files are still the originals, and to remove the directory without restoring. Ctrl-C or TERM while saving now removes the partial directory (exit 130 or 143); only SIGKILL can leave one.
- `report/matrix-check.sh` check 5 interrupts backup creation for real: a `cp` on `PATH` writes 10 bytes of `.tools/devcli/dev.jsonc` into the backup and hangs, and the check sends SIGKILL to the run. It then checks that the backup is partial and has no marker, both files are unchanged, the next run refuses with exit 2 and says not to restore, the files are still unchanged, and after removing the directory as told a run exits 0 with the files unchanged and no backup left. Check 3 now also checks that a failed restore keeps the marker and that the refusal says to restore from the backup.

### Fix pass: review round 4

- M6 fixed. `matrix.sh` installs its three traps once, before the lock `mkdir`, and never replaces them. The INT and TERM handlers only `exit 130` or `exit 143`. One EXIT handler, `cleanup`, does all cleanup, and a `phase` variable decides what it does: `none` (the lock is not ours) touches nothing; `saving` (no config changed) removes the possibly partial backup; `changed` restores from the backup. `phase` becomes `changed` only after the `complete` marker is written, so the handler restores only from a completed backup, and no signal can run a stale handler that discards the backup before the restore. `cleanup` ignores INT and TERM first, so a second signal cannot cut the restore short. A signal between the `mkdir` and `phase=saving` leaves an empty directory without the marker, which the refusal message already says to remove.
- The handoff the review reproduced no longer exists, so no check can land in it. `report/matrix-check.sh` now sends TERM at the two points next to where it was: check 6, from a `cmp` on `PATH` while the saved legacy copy is compared (the last step before the marker): exit 143, files unchanged, no backup left. Check 7, from a DevCli stub during the first classifier run, after both config files were replaced: exit 143, both files restored, no backup left.

### Review disposition

Round 5 at `ee2a8aff33b5e80c2187e2c2f3714938561c8680` (general, effort 2) closes the review as **clean**. All six bugs (M1–M6) are fixed, with no open findings, suggestions, nits or exceptions. One EXIT handler now owns cleanup throughout the run. The implementer recorded 31 passing scratch checks, including TERM before backup completion and after configuration changes. Both cases preserved both originals and released the lock. The build and audit passed with one unrelated audit warning. Hosted checks remain for the PR. See the [framework](review/review-framework.md) and [round 5 verdict](review/round-5/verdict.json).

Round 4 at `c4f4e9e1dc884361779602b061e35139ddb6988f` (general, effort 1) requests a fix pass. Five bugs are fixed (M1–M5) and one is open (M6). No suggestions, nits or exceptions. The 25 recorded scratch checks cover incomplete backups and recovery. A targeted Bash signal check confirmed that TERM can still discard the backup and then invoke the EXIT restore handler during the trap handoff. Use one cleanup handler that checks the marker before restoring. See [framework](review/review-framework.md) and [round 4](review/round-4/merged.md).

Round 3 at `55bb012ffe33aa7bc863aa26375789705f726423` (general, effort 2) requests a fix pass. Four bugs are fixed (M1–M4) and one is open (M5). No suggestions, nits or exceptions. The recorded 16 scratch checks cover ordinary backup and restore failures and overlapping runs. The recovery instructions still treat an interrupted backup as complete. Publish verified copies together before changing either config and distinguish incomplete saves in the recovery message. See [framework](review/review-framework.md) and [round 3](review/round-3/merged.md).

Round 2 at `e95afabf649d6dcc3e92665e0a40be7fb32f8568` (general, effort 2) requests a fix pass. Two bugs are fixed (M1, M2) and two are open (M3, M4). No suggestions, nits or exceptions. The recorded clone, linked checkout, interrupt and classifier failure checks cover the original findings. Failed backups or restores can still lose configuration, and the overlapping runs observed during validation can restore scratch data. See [round 2](review/round-2/merged.md).

Round 1 at `43ce2ac97fc48c8742b850a46a96fb2be167c759` (general, effort 2) requests a fix pass. Two bugs remain open, M1 and M2. The three renames preserve the recorded blobs. The validation scripts depend on temporary paths and can delete unrelated worktree state. Hosted checks remain pending. See [framework](review/review-framework.md) and [round 1](review/round-1/merged.md).

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Blocked — open M3, M4
- Round 3: Blocked — open M5
- Round 4: Blocked — open M6
- Round 5: Done
## Notes

### Pilot record (before the move)

- Tools: `ganda` 1.0.0-beta.40+8b374b1a (contains Ganda 878 at 4310870a, 879 at 4d9415bf, 880 at 07370437). `./bin/dev` built from 5e5f220b (contains 630-002). DevCli package version 4.0.0-beta.25 (`source/Directory.Build.props`). .NET SDK 11.0.101. git 2.56.1.
- Tracked paths: `.timewarp/dev.jsonc` (f9757407), `.timewarp/line-cap-baseline.json` (6cc5ee17), `.timewarp/suppression-baseline.json` (db5bed07); six executable hooks in `.githooks/`. `core.hooksPath=.githooks` (local scope). origin/master 39ba0ebf holds the same three blobs and no `.tools/`.
- Effective config: `checkVersionConfig` empty (packages derived, feeds nuget.org); `attestation` unset (warn on PR and merge, require on release); `pullRequestBuild.buildPaths` `readme.md`, `assets/logo.png`; `nonBuildPaths` `skills/**`, `.agent/**`, `.claude/**`. No `ganda.jsonc`. No `source-comments` or `region-annotations` baseline (`source-comments` is off; `region-annotations` has nothing to record).
- Baseline comparisons: `analyzer-suppressions` 285 suppressions in 106 files, none above the baseline; `source-file-line-cap` 21 recorded files, none over.
- Pre-move pull request decisions (scratch clone): kanban-only skip, `.claude/pilot.txt` skip, `readme.md` build, `source/` build; with no `dev.jsonc`, `.claude/pilot.txt` builds. Green key at b03243e9: b5378a29…, 1395 tree entries.

### Move and verification

- Baseline comparisons keep inherited entries and ratchets: the post-move audit compares the moved files with origin's legacy copies and passes (285, none above). With a temporary `#pragma warning disable CA1822` and 30 extra lines in `skills/tw-nuru/SKILL.md`, `analyzer-suppressions` and `source-file-line-cap` both fail, and the message names `.tools/ganda/audit/suppression-baseline.json`. Both edits were reverted.
- Green key: the pure-move commit 09d06c34 has key 0d88ddc6… with the same 1395 tree entries; `git diff -M` from b03243e9 shows only the three `R100` renames. So the key changed only for the moved inputs.
- Attestation parity: `ganda repo attest status` keys on the tree (13565888 at 09d06c34), so the move needs a fresh attestation like any other input change. Ganda 879 pins that its CI classifier and both green-key manifests count `.tools/` and `.timewarp/` as build inputs. The host audit step attests the pushed head.
- Kept in place: `.github/`, `.vscode/`, `.config/`, MSBuild and NuGet files, `.editorconfig`, `.gitignore` (its `/.timewarp/signals/` entry is Ganda walk state in origin-home, not a tracked resource), the shared instructions in `.agent/` and `.claude/` (Nuru has no root `AGENTS.md` or `CLAUDE.md`), `kanban/`, `tools/`.

### Hooks not moved

`core.hooksPath` is shared by every linked worktree, and three live worktrees exist (origin-home master, task 604, this one). `ganda hooks install attest --layout tools` repoints only after every live worktree has the six hooks under `.tools/ganda/hooks/` as executable regular files, which needs a merged staged directory and every worktree updated first. A walk cannot do that inside one pull request, and changing the shared setting from an unattended walk would change hook behavior for the other worktrees. The task allows hooks only when the move keeps `core.hooksPath` and trust behavior. So the hooks stay in `.githooks/` and `core.hooksPath` stays `.githooks`.

### Rollback (exercised)

Procedure: `git mv` each file back to its `.timewarp/` path with the same bytes (`.tools/devcli/dev.jsonc` to `.timewarp/dev.jsonc`, both baselines to `.timewarp/`), change no entry in the same commit, commit. No tool downgrade is needed. ganda 878 and 879 and DevCli 630-002 read both paths.

Exercised in a scratch clone (`/tmp/630-003/rb`) whose origin master is this branch's product head (f9de99ec, the `.tools` layout), with the same `ganda` and `./bin/dev`:
- Restored files: `.timewarp/dev.jsonc` (f9757407), `.timewarp/line-cap-baseline.json` (6cc5ee17), `.timewarp/suppression-baseline.json` (db5bed07). The blob ids match the pre-move record. `.tools/` is gone. Settings: `core.hooksPath` was not touched, so nothing to restore.
- `ganda repo audit`: `analyzer-suppressions` (285, none above; compared with origin's `.tools` copy), `source-file-line-cap` and `workflow-packages-read` pass. The two errors (`runner-group`, `self-hosted-runner`: `gh repo view` cannot read a local bare remote) and the warnings (no `bin/dev`, the scratch `core.hooksPath=/dev/null`) come from the scratch setup, not the rollback.
- A raised suppression after rollback fails and names `.timewarp/suppression-baseline.json`.
- The classifier reads the restored legacy file: `.claude/pilot.txt` skips the build.

### Rollout constraints for Flow 266

- Every machine that walks, audits, attests or merges Nuru must run a `ganda` that contains 878 and 879 before this merges. An older `ganda` fails every recorded baseline entry, and its `analyzer-suppressions --fix` would re-seed `.timewarp/suppression-baseline.json` from the current tree. This pilot checked only this machine.
- The single-step move (no identical-copy stage) is safe only where DevCli is built from source or pinned at 4.0.0-beta.25 or later. A repo that pins an older DevCli package keeps identical copies first.
- A test scenario for config discovery must change a non-markdown path: markdown outside `source/`, `tests/`, `tools/` and `msbuild/` is a default non-build path, so a `.md` change skips the build with or without the config.
- Hooks need a separate staged change per repo: merge `.tools/ganda/hooks/`, bring every live worktree up to that merge, then run `ganda hooks install attest --layout tools`. Plan it outside unattended walks.
- Older task branches that still edit `.timewarp/suppression-baseline.json` merge through git rename detection. A branch created after this merge should edit `.tools/ganda/audit/suppression-baseline.json`.

## Checklist additions

- Hosted audit and PR CI for checklist item 3 run in the walk after the push (host audit step and CI). Item 3 is left unticked until they pass.

## Refactor proposal

None.

## Spec corrections

None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 45cfc7ba-8c2a-4936-bfbc-0344168fa176, max-turns 500, Done — 2026-12-19T05:44:17Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2026-12-19T05:45:39Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 881795e9-4779-4294-abde-7e1a1a3412e2, max-turns 500, Done — 2026-12-19T05:52:55Z
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7c730419-79ff-4cc8-80ba-ef3f932c3297, max-turns 500, Done — 2026-12-19T06:00:37Z
- Implement oracle: implement-fix-4 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session cb3fde0b-9ef6-4e01-ae11-b6841ef95bbf, max-turns 500, Done — 2026-12-19T06:07:43Z
- Implement oracle: implement-fix-5 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ee87b9da-a30d-4474-bb78-ebf64eb1ef2a, max-turns 500, Done — 2026-12-19T06:15:15Z
