# Task 636 — work

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru (filter: TimeWarp.Nuru*).
- Bump TimeWarp.Nuru 4.0.0-beta.22 -> 4.0.0-beta.26 (dev-only: this repo produces this package).
- Do not change <Version> in source/Directory.Build.props; the wave merges this task and does not release this repo.
- After the bump, build; commit the bump.
- For each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never auto-fix an id whose fix deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.

## Notes

- The only consumer of the `TimeWarp.Nuru` package pin is the task 570 proof runfile
  (`kanban/done/570-capture-nururouteexample-proof-sample/proof/calc.cs`); the product and tests use
  project references. The `Directory.Packages.props` comment says a bump means rerunning
  `proof/capture.sh`, so this walk reran it on beta.26: `8 PASS`, `0 FAIL`, and every file under
  `capture/` came out byte-identical to the beta.22 capture (no diff).
- The runfile's restore resolved `TimeWarp.Nuru/4.0.0-beta.26` (checked in its `project.assets.json`).
- Version references that named beta.22 were updated to beta.26: the props comment, `calc.cs`
  header comment, `capture.sh` header comment, and `readme.md` (history line, and the "newest on
  nuget.org" date, checked against the nuget.org flat container on 2026-12-21).
- No new diagnostic ids: the build is clean, so no `ganda repo fix` run was needed.
- `<Version>` in `source/Directory.Build.props` is unchanged.

## Results

Bumps the dev-only `TimeWarp.Nuru` pin in `Directory.Packages.props` from 4.0.0-beta.22 to
4.0.0-beta.26 (newest on nuget.org). Its only consumer is the task 570 `[NuruRouteExample]` proof
runfile; the recapture on beta.26 passes 8/8 checks with output byte-identical to beta.22, and the
version references in the props comment and the proof's `calc.cs`, `capture.sh`, and `readme.md` now
name beta.26. The build introduces no new diagnostics, so no code fixes were needed. The package
`<Version>` is unchanged; this repo is not released by the wave.

### How to validate

- Smoke: `./kanban/done/570-capture-nururouteexample-proof-sample/proof/capture.sh`
  Expect: `8 PASS`, `0 FAIL`, and `git status` shows no change under `proof/capture/`.
- Smoke: `./bin/dev build`
  Expect: `Build succeeded`, no warnings.

Gates run on this tree:

- `./bin/dev build` — succeeded, no warnings or errors.
- Test files: none added or edited, and no production code changed; the proof capture
  (`proof/capture.sh`) is the package's only consumer and printed `8 PASS`, `0 FAIL` with no output diff.
- `ganda repo audit --fix` — see below.
