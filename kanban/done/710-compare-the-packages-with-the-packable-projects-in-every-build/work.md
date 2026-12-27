## Session

- Task 710 implementer, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T16:08:10Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ad15e734-2a95-4be1-812e-f02b71e61645, max-turns 80, artifacts verdict.json — 2026-12-27T16:10:05Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T16:18:54Z

## Goal (implementer restatement)

- Compare the packages with the packable projects in every build.
- RR-ci-tool-08: The build stage does not compare the packages with the packable projects.
- Confirm first that a packable project that is missing from the build list still gives a green build.
- Compare in the build stage. Keep the hand-written list, because two of its projects are not packable.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- If the finding does not hold in the current code, drop that part and say so in work.md.
- M1 — Delete the *.nupkg files in artifacts/packages before the project loop. Test with an old-version package and confirm an unchanged build repacks all five packages.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Confirmed RR-ci-tool-08 before editing. MSBuild reported IsPackable=true and PackageId=Probe710 for a temporary source/probe710/probe.csproj outside the build list. The original build exited 0 with five packages and no Probe710 package. The workflow checked the main package layout and configuration only. The release comparison moved to source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs. Green-key carry also checked filenames. Both use CiRunPromotion.VerifyPackageSet.

M1 — CI runners start from a fresh checkout. The clean command only removes bin and obj directories. Before the cleanup fix, a temporary unlisted Probe710 project and a seeded Unexpected710.nupkg produced exit 1 with both missing and unexpected filenames. Both fixtures were removed. The new cleanup removes seeded packages before comparison.

## Results

The local build and CI build stage now compare package filenames against MSBuild's packable projects and the repository version before reporting success. They share the green-key carry check and report missing and unexpected filenames together. After restore, the build removes top-level *.nupkg files from artifacts/packages so leftovers cannot hide an omitted project or fail a valid rebuild. Downloaded artifacts still undergo comparison without cleanup. The ordered build list still includes the non-packable analyzer and build projects.

### Review disposition

Clean after 2 rounds (effort 1, general reviewer). One finding was raised: M1 (bug), fixed in 9aeaf5954. Final counts are 0 open, 1 fixed, 0 wontfix. The record is in `review/review-framework.md`, `review/round-1/` and `review/round-2/`.

### How to validate

- Smoke — Seed artifacts/packages with a copy of the DevCli package named TimeWarp.Nuru.DevCli.4.0.0-beta.27.nupkg. Run `./bin/dev build` twice without changing inputs. Both runs passed and evaluated eight projects.
- Expect — The beta.27 file disappeared and each log reported five newly created beta.32 packages. The directory held exactly those five files after each run.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/promotion-03-package-set-verification.cs` passed all 6 tests, including cleanup of matching and old packages while keeping an unrelated file.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/packable-projects-02-derivation-fixture.cs` passed 4 tests in the initial pass.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 23 tests in the initial pass.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings (task 716 landing, task store read and unmatched paths).
