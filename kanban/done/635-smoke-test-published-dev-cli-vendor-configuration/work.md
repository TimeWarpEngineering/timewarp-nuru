# Work: 635 Smoke test published DevCli vendor configuration

## Goal (implementer restatement)

Goal: add a focused runtime consumer test that verifies the packaged DevCli actually honors the vendor config (`.tools/timewarp/dev-cli/dev.jsonc`) when a consumer invokes it.

- Add the smoke check to the local release consumer harness using the version on the requested NuGet feed, the harness's clean scratch environment, and a minimal consumer project.
- Exercise a deterministic observable configuration behavior from `.tools/timewarp/dev-cli/dev.jsonc`; the legacy and pilot files should be absent.
- Verify the smoke against freshly packaged candidate bytes without requiring that candidate to be published first.
- Preserve existing support for verifying older releases whose DevCli predates vendor-path support.
- Include the new smoke outcome in the generated release summary.
- Update the local verification skill to document the new check and coverage.
- Keep existing source-level and hosted compile coverage in place.
- Run the normal product gates; the normal `ganda audit --fix` carries the next beta version per released-version.
- Record how to validate in work.md.
- Preserve the current package set and vendor layout.

## Results

The local release consumer harness (`skills/tw-nuru-verify/scripts/nuru-consumer-check.sh`) gains a `devcli` step, on by default. In its clean scratch environment it builds a minimal consumer from `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` at the version on the requested feed, plus the TimeWarp.Amuru pins from `Directory.Packages.props`. It then runs the packaged `dev check-version` in a fresh git repo that holds only `.tools/timewarp/dev-cli/dev.jsonc`. The file sets `checkVersionConfig.feeds` to a sentinel name. An unknown feed is a configuration error before any lookup, so the run needs no network and must exit 1 naming the sentinel, with no conflict warning. A control run without the file must take the defaults. A release whose DevCli predates the vendor path (4.0.0-beta.25 and older) gets `N/A`, which does not fail the run. `summary.md` gets a "DevCli vendor config smoke" line (PASS, FAIL or N/A) and devcli rows in the release verdict table. `SKILL.md` documents the step, its evidence files, its coverage, and how to build a candidate into a local feed. The hosted `tests/devcli-consumer-check` compile and the `dev-cli-config-*` source tests are unchanged. `ganda repo audit --fix` bumped `source/Directory.Build.props` to 4.0.0-beta.26.

- `skills/tw-nuru-verify/scripts/nuru-consumer-check.sh`: the `devcli` step, the `N/A` outcome (devcli only), the doctor checks (git, Amuru pins), the Amuru pins in `environment.txt`, and the summary line.
- `skills/tw-nuru-verify/SKILL.md`: the failure row (nuru#469/#470), the candidate recipe, `--steps`, exit codes, the step description, the evidence tree, and the DevCli coverage paragraph.
- `source/Directory.Build.props`: 4.0.0-beta.25 → 4.0.0-beta.26 (audit `--fix`).

Gates:

- `./bin/dev build`: exit 0, 0 errors.
- Test files: none added or edited. The change is a bash harness and a skill doc. No C# production code changed, so no Jaribu test file covers it. The harness runs below are its tests.
- `skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.25 --steps devcli`: exit 0. launch PASS, devcli N/A ("TimeWarp.Nuru.DevCli 4.0.0-beta.25 predates the vendor config path"). Summary: "Release verdict (launch, cache, probes, cli, devcli): **PASS**: 1 passed, 0 failed, 1 not applicable".
- Candidate `4.0.0-t635.1` (TimeWarp.Nuru, TimeWarp.Nuru.Analyzers and TimeWarp.Nuru.DevCli, built from this branch into `/tmp/t635-feed`, never published), `--source /tmp/t635-feed --version 4.0.0-t635.1 --steps cache,devcli`: exit 0, 5 passed. The devcli consumer compiles. With the vendor file, stderr is `Error: checkVersionConfig.feeds in dev.jsonc has unknown feed(s): 'nuru-verify-vendor-sentinel'`, exit 1. Without it, stderr is `Error: no packable projects found under source/ ...`, exit 1. The cache step matched 32 packages, and the global cache has no t635 entries.
- `ganda repo audit --fix`: exit 0, 45 passed, 0 failed, 1 warning (`task-live-dead-end`: store read failed). It bumped the version, which is committed with this change.


### Release verification

- PR #471 merged at `df5905fc` with the Ganda audit-applied beta bump. [Master CI run 50515567181](https://github.com/TimeWarpEngineering/timewarp-nuru/actions/runs/50515567181) uploaded `Packages-790`. The release dry-run verified the merge tree attestation with `tw-audit-1`.
- [Beta.26](https://github.com/TimeWarpEngineering/timewarp-nuru/releases/tag/v4.0.0-beta.26) promoted the CI artifact via trusted publishing in [run 50516778662](https://github.com/TimeWarpEngineering/timewarp-nuru/actions/runs/50516778662). All six packages are listed on NuGet.org.
- Published consumer verification passed 45 checks with zero failures and zero doc defects, including the three DevCli checks covering compilation, vendor-only config, and the absent-config control.
- A downstream dry-run previewed 26 repositories, with two releases, 23 pin-only bumps, and one unchanged. No live wave ran.

### How to validate

Smoke:

```bash
# A release that predates the vendor path: N/A, exit 0
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.25 --steps devcli

# A candidate built from this branch, not published
dotnet build source/timewarp-nuru/timewarp-nuru.csproj -c Release -p:Version=4.0.0-t635.1 -p:PackageOutputPath=/tmp/t635-feed/
dotnet build source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj -c Release -p:Version=4.0.0-t635.1 -p:PackageOutputPath=/tmp/t635-feed/
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --source /tmp/t635-feed --version 4.0.0-t635.1 --steps cache,devcli
```

Expect:

- beta.25: exit 0. `summary.md` shows `DevCli vendor config smoke ... **N/A** (TimeWarp.Nuru.DevCli 4.0.0-beta.25 predates the vendor config path)`.
- Candidate: exit 0, 5 passed. `summary.md` shows `DevCli vendor config smoke ... **PASS**`. `devcli/01-vendor.log` lists only `.tools/timewarp/dev-cli/dev.jsonc` and has the `unknown feed(s): 'nuru-verify-vendor-sentinel'` error. `devcli/02-no-config.log` has `no packable projects found under source/` and no sentinel.
- CI: the `DevCli consumer check` (samples stage) and the `dev-cli-config-*` tests run unchanged.

### Review disposition

Round 1, roster general, effort 2 (by-diff, 320 lines). Disposition: **clean**. Findings: none (0 open, 0 fixed, 0 wontfix). The implementer restatement matches the task. Framework: `review/review-framework.md`. The host records `review/round-1/` from this round.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1fc47cd6-c13e-49a8-84af-6083e8fb8d15, max-turns 500, Done — 2026-12-19T16:47:27Z
- Review oracle: round 1, general, effort 2, clean — 2026-12-19
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28f33-fabe-7ae1-ada4-304db32a003c, max-turns 120, artifacts verdict.json — 2026-12-19T16:58:54Z

## Review

- Round 1: Done
