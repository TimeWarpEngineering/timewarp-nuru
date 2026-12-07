# Bump pins in TimeWarpEngineering/timewarp-nuru

## Description

Bump pins in TimeWarpEngineering/timewarp-nuru.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Contracts 2.0.0-beta.36 -> 2.0.0-beta.37 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator 15.0.0-beta.10 -> 15.0.0-beta.11 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator.Generators 15.0.0-beta.10 -> 15.0.0-beta.11 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 4.0.0-beta.20 to 4.0.0-beta.21 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Move the central pins in `Directory.Packages.props` to the versions released upstream in this wave: TimeWarp.Contracts 2.0.0-beta.37, and TimeWarp.Mediator plus TimeWarp.Mediator.Generators 15.0.0-beta.11. TimeWarp.Nuru ships these as real dependencies, so they must not lag. Bump the package version in `source/Directory.Build.props` from 4.0.0-beta.20 to 4.0.0-beta.21 (hyphen suffix).

Acceptance criteria:
- The three pins read the released versions.
- `<Version>` is 4.0.0-beta.21.
- The solution builds and the tests that cover the generated mediator and referenced Operation contracts pass with the new packages.

## Session

- Minted by ganda task wave run 20261206T211935Z-5dd746
- Implementer: pins and version bumped; Contracts beta.37 nuspec checked, it depends on TimeWarp.Mediator 15.0.0-beta.11. generator-46 did not compile standalone (RCS1021, three block-bodied lambdas) with the old pins too; converted them to expression-bodied lambdas.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 698f74ff-5f69-4f85-a6b2-7764cac97c4d, max-turns 500, Done — 2026-12-07T07:41:34Z
- Reviewer: general, grok, effort 1, round 1 (2026-12-07). No harness session id was on the review prompt.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 2933def0-0258-4ae0-b39c-fec7dc8d5416, max-turns 80, artifacts general.md, merged.md — 2026-12-07T07:47:47Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9a633dbc-7b5d-4fa0-b95a-897446192f19, max-turns 500, Done — 2026-12-07T07:49:43Z
- Reviewer: general, grok, effort 1, round 2 (2026-12-07). No harness session id was on the review prompt.

## Results

Moves TimeWarp.Contracts to 2.0.0-beta.37 and TimeWarp.Mediator and TimeWarp.Mediator.Generators to 15.0.0-beta.11 in `Directory.Packages.props`; Contracts beta.37 depends on Mediator beta.11, so the three move together. Bumps TimeWarp.Nuru to 4.0.0-beta.21 in `source/Directory.Build.props` and rewrites the changelog's Unreleased Dependencies bullet to name the new Contracts and Mediator pins. The standalone runfile `generator-46-generated-mediator.cs` failed to compile with RCS1021 before this change (it fails the same way on the old pins); its three single-statement async handler lambdas are now expression-bodied. They return Unit or nothing, which Nuru does not print, so test behavior is unchanged.

### How to validate

Smoke: `./bin/dev build`, then `dotnet run --file tests/timewarp-nuru-tests/generator/generator-46-generated-mediator.cs` and `dotnet run --file tests/timewarp-nuru-tests/generator/generator-59-referenced-operation-endpoints.cs` (run `ganda runfile cache --clear` first).
Expect: build succeeds and packs `TimeWarp.Nuru.*.4.0.0-beta.21.nupkg`; generator-46 passes 7/7, generator-59 passes 9/9.

Gates run:
- `./bin/dev build`: succeeded, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-nuru-tests/generator/generator-46-generated-mediator.cs`: 7 passed (the dev CLI `test` takes no file arguments).
- `dotnet run --file tests/timewarp-nuru-tests/generator/generator-59-referenced-operation-endpoints.cs`: 9 passed.
- `./bin/dev deps check`: not run; this dev CLI has no `deps` command.

Fix pass (review round 1, M1): `changelog.md` only, the Unreleased Dependencies bullet now states one current set (Contracts 2.0.0-beta.37, Mediator and Mediator.Generators 15.0.0-beta.11).
- `./bin/dev build`: succeeded, 0 errors.
- Test files: none rerun; the fix touched no code or test file.

### Review

Round 1, effort 1, reviewer general. That round ended with 1 bug open (M1), 0 fixed, 0 wontfix. Ledger: `review/round-1/merged.md`.

Round 2, effort 1, reviewer general. Re-read the changelog fix against the pins. M1 is fixed. No new findings. Final counts: 1 bug fixed, 0 open, 0 wontfix. Disposition: clean. Ledger: `review/round-2/merged.md`. Disposition file: `review/disposition.md`. Framework: `review/review-framework.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
