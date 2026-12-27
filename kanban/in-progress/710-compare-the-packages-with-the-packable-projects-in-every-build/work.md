## Session

- Task 710 implementer, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T16:08:10Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ad15e734-2a95-4be1-812e-f02b71e61645, max-turns 80, artifacts verdict.json — 2026-12-27T16:10:05Z

## Goal (implementer restatement)

- Compare the packages with the packable projects in every build.
- RR-ci-tool-08: The build stage does not compare the packages with the packable projects.
- Confirm first that a packable project that is missing from the build list still gives a green build.
- Compare in the build stage. Keep the hand-written list, because two of its projects are not packable.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- If the finding does not hold in the current code, drop that part and say so in work.md.

## Review

- Round 1: Blocked — open M1

## Notes

Confirmed RR-ci-tool-08 before editing. MSBuild reported IsPackable=true and PackageId=Probe710 for a temporary source/probe710/probe.csproj outside the build list. The original build exited 0 with five packages and no Probe710 package. The workflow checked the main package layout and configuration only. The release comparison moved to source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs. Green-key carry also checked filenames. Both use CiRunPromotion.VerifyPackageSet.

## Results

The local build and CI build stage now compare package filenames against MSBuild's packable projects and the repository version before reporting success. They share the green-key carry check and report missing and unexpected filenames together. The ordered build list still includes the non-packable analyzer and build projects.

### How to validate

- Smoke — Run `./bin/dev build`. Passed with eight evaluated projects and five packages.
- Expect — Add a temporary project under source with IsPackable=true and PackageId=Probe710 outside the build list, place Unexpected710.nupkg in artifacts/packages and repeat the build. Observed exit 1 with missing Probe710.4.0.0-beta.32.nupkg and unexpected Unexpected710.nupkg. Removed both fixtures.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/promotion-03-package-set-verification.cs` passed 5 tests after renaming the lambda parameter to resolve TWA0023 in the initial three-file run.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/packable-projects-02-derivation-fixture.cs` passed 4 tests in that run.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 23 tests in that run.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings (kanban landing, task store read and unmatched paths).

The comparison checks filenames. CI cleans first. A local build can retain a matching file from an earlier run. No release was run.
