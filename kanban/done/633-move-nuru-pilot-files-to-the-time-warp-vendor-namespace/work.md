# Work: 633 Move Nuru pilot files to the TimeWarp vendor namespace

## Goal (implementer restatement)

Move the three files migrated by Nuru 630-003 into the TimeWarp vendor layout once local, CI and linked-worktree consumers support both layouts. Coordinate with Flow 270 and Ganda 898.

- Confirm compatible DevCli and Ganda builds are available and used by every environment that reads or audits these files.
- Verify support for comparing the audit baselines across the rename.
- Move only `.tools/devcli/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`.
- Move `.tools/ganda/audit/{line-cap-baseline,suppression-baseline}.json` to the same filenames under `.tools/timewarp/ganda/audit/`.
- Preserve the file bytes and verify effective config and audit ratchets.
- Verify clean and linked-worktree discovery, CI and green-key classification, local and hosted audit, and attestation.
- Exercise rollback to the pilot paths and record both environments and results.
- No other directories or hooks move. No package release and no rollout to other repositories.

## Results

Nuru's DevCli config and Ganda audit baselines now live in the TimeWarp vendor namespace of the shared `.tools` layout (Flow 270). A pure `git mv` with unchanged bytes moved `.tools/devcli/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, and `.tools/ganda/audit/line-cap-baseline.json` and `.tools/ganda/audit/suppression-baseline.json` to `.tools/timewarp/ganda/audit/`. No pilot copy is kept, because every consumer reads the vendor path. DevCli reads it since Nuru 632, and this repo compiles DevCli from its own source (`./bin/dev` was self-installed at e1b64d65, which contains 632). CI runs `dotnet run --file tools/dev-cli/dev.cs` from source, so classify, green-key and the stage jobs read the vendor path with no package bump. The installed `ganda` is 1.0.0-beta.40+23859d8d, which is the Ganda 898 land commit, and it reads the vendor config and baselines for the checkout and, separately, the pilot baselines on origin/master. The only other edits are the two `workflow.yml` comments and the live-example pointer in the DevCli migration notes, which now name the vendor path. No other directory or hook moves, and nothing is released. `report/verify.sh` checks the move from a scratch linked worktree and a scratch clean clone, and all 18 checks pass. Those checks cover preserved bytes, effective config from the root and from a nested directory, the move-only pull request building, audit ratchets on the vendor files, and rollback to the pilot paths with its own ratchet. The hosted audit, CI and attestation run in the walk's later host steps.

### How to validate

- Smoke: `bash kanban/in-progress/633-move-nuru-pilot-files-to-the-time-warp-vendor-namespace/report/verify.sh .` from this worktree, with a `./bin/dev` built from source that contains Nuru 632, and `ganda` at or after Ganda 898.
  Expect: 18 `PASS` lines, `failures: 0`, exit 0, and no scratch worktree left in `git worktree list`.
- Smoke: `ganda repo audit --verbose`.
  Expect: `analyzer-suppressions` reports 285 suppressions, none above the baseline, and `source-file-line-cap` passes.
- Smoke: add `#pragma warning disable CA1822` to any `.cs` file and run `ganda repo audit`.
  Expect: `analyzer-suppressions` fails and names `.tools/timewarp/ganda/audit/suppression-baseline.json`. Then revert the edit.
- Smoke: pull request CI on this branch.
  Expect: `changes` writes `code=true` (the workflow edit and the `.tools/` paths are build paths), green-key computes a fresh key, and the required checks run and pass.

Gates (tree 6cc330b0 plus the kanban files):

- `./bin/dev build`: pass (exit 0). Run once after `dotnet run --file tools/dev-cli/dev.cs -- self-install` (exit 0), because the old `./bin/dev` was built at 0fd51389, before 632.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs`: PASS, 16/16. Not edited. It covers the `workflow.yml` comment edit (`Workflow_skips_stages_and_republishes_carried_packages`) and pins the vendor paths as green-key code inputs. Standalone runfile (`#if !JARIBU_MULTI`).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-cli-config-02-vendor-path.cs`: PASS, 10/10. Not edited. It covers vendor-path discovery, the classifier, and the move building. Standalone runfile, which CI also compiles into the multi assembly.
- `bash report/verify.sh .`: 18/18 PASS ([report/verify-output.txt](report/verify-output.txt)).
- `ganda repo audit --fix`: pass, 45 passed, 0 failed, 1 warning (`task-live-dead-end`: task 604's store read failed; not this change). `--fix` changed no tracked file. It wrote the ignored `.vscode/settings.json`, which cleared the `vscode-window-icon` advisory.

Evidence:

- [report/verify.sh](report/verify.sh): the reproducible check. It never edits the checkout. It uses a detached scratch linked worktree, which shares the real origin/master, and a `--no-local` clean clone, and removes both on exit, including on Ctrl-C. It reuses `kanban/done/630-003-…/report/classify.sh`.
- [report/verify-output.txt](report/verify-output.txt): the run at 6cc330b0.
- [report/post-move-audit.txt](report/post-move-audit.txt): `ganda repo audit --verbose` in this worktree after the move. The repository passes. `analyzer-suppressions`: 285, none above the baseline. `source-file-line-cap`: pass. There were two advisory warnings, neither from this change: `task-live-dead-end` (task 604's store read) and `vscode-window-icon` (`--fix` handles it).

### Environments

- Local: Linux 7.3.6 (omarchy), git 2.56.1, `ganda` 1.0.0-beta.40+23859d8d (Ganda 898 landed at 23859d8d), and `./bin/dev` 1.0.0+e1b64d65 (contains Nuru 632, PR #469). The linked worktrees here are this task worktree and the `verify.sh` scratch worktree, and the clean checkout is the `verify.sh` clone. The origin-home master and task 604 worktrees keep reading their own checkouts, which have the pilot files, until they update. Both layouts are supported, so neither breaks.
- CI (GitHub Actions): every DevCli step runs `dotnet run --file tools/dev-cli/dev.cs`, so it uses this branch's DevCli source, which contains 632. CI does not run `ganda`. It checks the attestation note, which signs the tree and not any baseline path. `GreenKeyManifest.IsCodeInputPath` is true for all three vendor paths, so this PR gets a fresh green key and runs the required checks.

### Rollback

Run `git mv` on each file back to its pilot path with the same bytes: `.tools/timewarp/dev-cli/dev.jsonc` to `.tools/devcli/dev.jsonc`, and both baselines to `.tools/ganda/audit/`. Change no entry in the same commit. No tool downgrade is needed, because DevCli 632 and Ganda 898 read every layout. `verify.sh` checks 12 to 15 run this rollback and pass. With the rollback, the classifier reads `.tools/devcli/dev.jsonc` (a `.claude/`-only change skips), the audit passes, and an extra suppression fails and names `.tools/ganda/audit/suppression-baseline.json`. In CI, the rollback is a revert pull request, and the same source DevCli reads the pilot path.

### Review disposition

Round 1 (2026-12-19), effort 2, roster `general`. Reviewed `4385859a60178bf436f79254872100a9cf64df89`. The implementer restatement matches the task. Counts: bug 0, suggestion 0, nit 0; open 0. Disposition: **clean**. No misread. The host writes `review/round-1/` from the review answer. Framework: `kanban/in-progress/633-move-nuru-pilot-files-to-the-time-warp-vendor-namespace/review/review-framework.md`.

## Review

- Round 1: Done
## Notes

- Checklist item 3 is not ticked. The local parts are verified and recorded above: clean and linked-worktree discovery, CI and green-key classification, local audit, and rollback. The hosted audit, pull request CI and attestation run in the host steps after this push. The review or merge step ticks the item once they are green.
- Branches made before this merge that edit `.tools/ganda/audit/suppression-baseline.json` merge through git's rename detection. New branches edit `.tools/timewarp/ganda/audit/suppression-baseline.json`, the first path the implementer brief names.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1fbadcac-9f9a-479a-8aa6-d97984eedb32, max-turns 500, Done — 2026-12-19T15:07:30Z
- Review oracle: round 1, effort 2, roster general (grok, model grok-4.7), clean, 0 findings — 2026-12-19
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28ed8-7aec-7bc0-b52e-bb15a2d9ce6a, max-turns 120, artifacts verdict.json — 2026-12-19T15:13:26Z
