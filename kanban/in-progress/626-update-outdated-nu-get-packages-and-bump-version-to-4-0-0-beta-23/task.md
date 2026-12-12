# Update outdated NuGet packages and bump version to 4.0.0-beta.23

## Goal (implementer restatement)

Bring every package `ganda nuget outdated` still reports in this worktree up to the listed
latest (minor and patch only; no majors), then set `<Version>` in `source/Directory.Build.props`
to `4.0.0-beta.23` so the next release can ship after this merges. The TimeWarp.Nuru self pin
stays at the last published package (`beta.22` once that exists; otherwise the latest published)
because `beta.23` is not on the feed yet. Any new NetAnalyzers diagnostics get fixed in code,
not suppressed.

Remaining work on this pass: bump `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` from
`3.0.0-beta.14` to `3.0.0-beta.15` (published after the first implement pass), then re-run
`ganda nuget outdated` and update anything else it reports so PR #462 can merge with a
clean pin set. Keep `CliFailure.Should_cancel_the_handler_token_on_ctrl_c` (already fixed:
`TryArm` captures the delay token before `Cancel()`). Acceptance: `./bin/dev build` is green,
the tests that cover the edited Amuru pins and the Ctrl+C CLI path pass, `./bin/dev deps check`
is clean if that verb exists, and `ganda nuget outdated` is empty except the self pin.

## Description

`ganda nuget outdated` on master (2026-12-12) reports 21 outdated packages: 2 minor, 19 patch,
no major. Update all of them, then bump the repo version so the merge can be released as
`4.0.0-beta.23` (`v4.0.0-beta.22` is already tagged and published).

## Requirements

Update every package `ganda nuget outdated` reports. At filing time that was:

| Package | From | To | Use |
|---|---|---|---|
| Microsoft.Extensions.Configuration | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.Binder | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.CommandLine | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.EnvironmentVariables | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.Json | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.UserSecrets | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.DependencyInjection | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Extensions.Hosting | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Http | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Extensions.Logging | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Logging.Abstractions | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Logging.Console | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Options.ConfigurationExtensions | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Extensions.Options.DataAnnotations | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Data.Sqlite.Core | 11.0.0 | 11.0.1 | library |
| Microsoft.Build.Utilities.Core | 18.12.2 | 18.13.1 | library (minor) |
| Microsoft.CodeAnalysis.NetAnalyzers | 11.0.100 | 11.0.101 | dev-only |
| CliFx | 3.0.1 | 3.1.0 | dev-only, benchmarks (minor) |
| System.CommandLine | 3.0.0 | 3.0.1 | dev-only, benchmarks |
| TimeWarp.Jaribu | 1.0.0-beta.21 | 1.0.0-beta.22 | dev-only, tests |
| TimeWarp.Nuru (self pin) | 4.0.0-beta.21 | 4.0.0-beta.22 | dev-only |
| TimeWarp.Amuru | 3.0.0-beta.14 | 3.0.0-beta.15 | library (added 2026-12-12) |
| TimeWarp.Amuru.Tools | 3.0.0-beta.14 | 3.0.0-beta.15 | dev-only, tests (added 2026-12-12) |

- Run `ganda nuget outdated` again in the task worktree and update whatever it reports then;
  the table is the filing-time snapshot.
- Fix any new analyzer diagnostics the `Microsoft.CodeAnalysis.NetAnalyzers` bump raises
  (warnings are errors). Fix the code; do not suppress.
- Bump `<Version>` in `source/Directory.Build.props` from `4.0.0-beta.22` to `4.0.0-beta.23`.
- Build and the CI test suite pass (`ganda runfile cache --clear` first).
- `ganda nuget outdated` reports nothing outdated after the change, apart from the
  `TimeWarp.Nuru` self pin, which cannot name `beta.23` before it is published.

## Checklist

- [x] Re-run `ganda nuget outdated` and update all reported packages
- [x] Fix any new analyzer diagnostics
- [x] Bump `<Version>` to `4.0.0-beta.23`
- [x] Build passes
- [x] Covering tests pass (CI runs the full suite)
- [x] `ganda nuget outdated` is clean
- [x] `CliFailure.Should_cancel_the_handler_token_on_ctrl_c` no longer throws `ObjectDisposedException`

## Session

- Created: 141c48b8-c825-4986-ba0c-e757a9f27e40 (2026-12-12)
- Implementation: Cursor Grok 4.6 (2026-12-12). Updated all 21 outdated pins, bumped `<Version>` to 4.0.0-beta.23, recaptured the task 570 proof on published TimeWarp.Nuru 4.0.0-beta.22.
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session f20db704-bf91-491b-aa0d-4dccf15ce4ff, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T00:51:25Z
- Review oracle: Claude Code (claude-opus-5-5), effort 2, roster general, turn cap 120, round 1, disposition clean — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1ceab8de-d601-4ee8-841b-a73753b6369a, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-12T00:52:46Z
- CI red (2026-12-12): PR #462 run 48909180985, job `test-multi`, one failure of 1000+: `CliFailure.Should_cancel_the_handler_token_on_ctrl_c` (`tests/timewarp-nuru-tests/routing/routing-43-cli-failures.cs:128`) threw `ObjectDisposedException: The CancellationTokenSource has been disposed.` `test-standalone`, `samples`, and `build` passed. The last 8 master runs were green, so suspect this branch: the TimeWarp.Jaribu beta.22 or Microsoft.Extensions 11.0.1 bump changing test order or timing. The test waits on a static `CommandStartedTaskCompletionSource`, so a stale completed source from an earlier test would let `SimulateCancelKeyPress` fire after the run's source is disposed. Reproduce in multi-mode (`ganda runfile cache --clear`, then `dotnet run tests/ci-tests/run-ci-tests.cs`), find the cause, and fix the test or the product race. Do not skip or delete the test.
- Implement oracle (fix pass): implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6), session current, Done — 2026-12-12. Cause was not a stale TCS: CI duration 0.01s and the other six `CliFailure` tests passed. `Cancel()` runs registrations on the calling thread, so a cooperating handler can finish and `RunWithSignalsAsync` can dispose the delay source before `TryArm` reads `.Token`. Captured the delay token before `Cancel()`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high, response model Grok 4.6 High), session 0446b062-f546-4810-8372-01e6befffdce, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T01:21:55Z
- Review oracle: Claude Code (claude-opus-5-5), effort 2, roster general, turn cap 120, round 2 (fix-pass delta), disposition clean — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f6868584-7af0-4ce3-9136-471682ab6c7b, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-12T01:23:41Z
- Scope added (Steven 2026-12-12, "add the amuru bump to 626 now"): `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` 3.0.0-beta.14 -> 3.0.0-beta.15 were published after the first implement pass and are still at beta.14 in `Directory.Packages.props`. Bump both, then run `ganda nuget outdated` once more and update anything else it reports. The launcher stopped the walk at the merge wait so this lands in PR #462 before the merge.
- Implement oracle (Amuru bump): implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6), session current, Done — 2026-12-12. Bumped TimeWarp.Amuru and TimeWarp.Amuru.Tools to 3.0.0-beta.15; `ganda nuget outdated` then reported nothing else.
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high, response model Grok 4.6 High), session dea3f530-6c26-4081-94b4-ba281eaeb63b, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T01:40:44Z
- Review oracle: Claude Code (claude-opus-5-5), effort 2, roster general, turn cap 120, round 3 (Amuru bump delta), disposition clean — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ec4f5100-225b-4dde-8adf-a8090032faf8, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-12T01:41:50Z

## Results

`Directory.Packages.props` now pins Microsoft.Extensions.* and Microsoft.Data.Sqlite.Core at 11.0.1, Microsoft.Build.Utilities.Core at 18.13.1, Microsoft.CodeAnalysis.NetAnalyzers at 11.0.101, CliFx at 3.1.0, System.CommandLine at 3.0.1, TimeWarp.Jaribu at 1.0.0-beta.22, TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.15, and the published-package proof pin TimeWarp.Nuru at 4.0.0-beta.22. `source/Directory.Build.props` `<Version>` is 4.0.0-beta.23 so the merge can release as that tag. `RunCliAsync` captures the delay cancellation token before `Cancel()`, so a cooperating handler that finishes during Ctrl+C cannot dispose that source under `TryArm` and throw `ObjectDisposedException` (PR #462 `test-multi` run 48909180985). NetAnalyzers 11.0.101 raised no new diagnostics. The Unreleased changelog names the current pins and this Ctrl+C fix. Recapturing `proof/capture.sh` on beta.22 reprinted root help at full first-column width (the 616 table change) and kept 8 PASS / 0 FAIL. `ganda nuget outdated` reports all packages up to date; the self pin cannot name beta.23 until that package is published.

### How to validate

Gates (this Amuru bump pass, 2026-12-12):

- `./bin/dev build`: pass (0 warnings, 0 errors; packed TimeWarp.Nuru.*.4.0.0-beta.23.nupkg).
- `ganda runfile cache --clear`, then one `./bin/dev test` with the files below (`test` has a `files` catch-all).
- `tests/timewarp-nuru-tests/routing/routing-33-json-args.cs`: 15/15 passed (Amuru `#:package` covering file).
- `tests/timewarp-nuru-tests/routing/routing-33b-json-args-stdin-and-defaults.cs`: 4/4 passed (Amuru `#:package` covering file).
- `tests/timewarp-nuru-tests/devcli/check-version-08-prerelease-distance.cs`: 14/14 passed (compiles DevCli content against TimeWarp.Amuru.Tools).
- `tests/timewarp-nuru-search-tests/search-05-search-query-output.cs`: standalone build fails CS0436 (generated `Mediator` vs `TimeWarp.Nuru.Search`). Pre-existing; the CI multi-mode assembly suppresses CS0436 and runs it.
- `tests/timewarp-nuru-tests/routing/routing-43-cli-failures.cs`: 7/7 passed (`Should_cancel_the_handler_token_on_ctrl_c` still green after the Amuru bump).
- `tests/timewarp-nuru-tests/repl/repl-42-ctrl-c-cancellation.cs`: 6/6 passed (covers `SimulateCancelKeyPress` after the `RunCliAsync` change).
- `./bin/dev deps check`: not run; this dev CLI has no `deps` command.
- `ganda nuget outdated`: "All packages are up to date!"

Smoke:

```bash
grep -E 'Include="(TimeWarp.Amuru|TimeWarp.Amuru.Tools|Microsoft.Extensions.Configuration|Microsoft.Data.Sqlite.Core|Microsoft.Build.Utilities.Core|Microsoft.CodeAnalysis.NetAnalyzers|CliFx|System.CommandLine|TimeWarp.Jaribu|TimeWarp.Nuru)"' Directory.Packages.props
grep '<Version>' source/Directory.Build.props
ganda nuget outdated
./bin/dev test tests/timewarp-nuru-tests/routing/routing-43-cli-failures.cs tests/timewarp-nuru-tests/routing/routing-33b-json-args-stdin-and-defaults.cs
```

Expect: Amuru and Amuru.Tools `3.0.0-beta.15`, Configuration and Sqlite.Core `11.0.1`, Build.Utilities.Core `18.13.1`, NetAnalyzers `11.0.101`, CliFx `3.1.0`, System.CommandLine `3.0.1`, Jaribu `1.0.0-beta.22`, TimeWarp.Nuru `4.0.0-beta.22`, `<Version>4.0.0-beta.23</Version>`, `ganda nuget outdated` prints that every package is up to date, and `Should_cancel_the_handler_token_on_ctrl_c` passes with exit 130 (no `ObjectDisposedException`).

### Review disposition

- Rounds: 3. Roster: general. Effort: 2 (by-diff budget: 260 lines in round 1, 431 in round 2, 525 in round 3).
- Round 2 covered the PR #462 `test-multi` fix pass (`TryArm` captures the delay token before `Cancel()`) and raised no findings.
- Round 3 covered the Amuru bump pass (`TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` 3.0.0-beta.15, plus the changelog bullet) and raised no findings.
- Counts (final): bug 0, suggestion 0, nit 0; 0 open, 0 fixed, 0 wontfix.
- Disposition: clean.
- Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
- Round 2: Done
- Round 3: Done
## Notes

Steven 2026-12-12: "create task to update launch and when complete release". After this
merges and master CI is green, the launcher session cuts `v4.0.0-beta.23` with `dev release`.

## Parked

2026-12-12 at merge: PR #462 CI is red; refusing merge. check 'test-multi' (run 48909180985) concluded failure.

No failing command output.
