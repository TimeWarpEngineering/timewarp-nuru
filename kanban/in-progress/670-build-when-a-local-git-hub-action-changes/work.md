## Session

- Implementation: Codex, task 670 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:40:11Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1eaff3d0-040c-4397-9f93-a491cfd3611b, max-turns 80, artifacts verdict.json — 2026-12-27T05:41:52Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:48:10Z

## Goal (implementer restatement)

- Build when a local GitHub action changes.
- **RR-devcli-06:** A pull request that changes only a local GitHub action skips build and test.
- **RR-ci-tool-11:** The list of paths that cannot break the build is kept in three places.
- T18: let `.github/actions/` build by default in the classifier. Add a test that compares `paths-ignore` in the workflow with the manifest's list.
- T19: ganda holds the same list with a parity test, so it changes when it takes the new DevCli.
- timewarp-architecture lists the folder by hand and can delete that line when it takes the new version.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Confirmed the classifier skipped local actions, including the workflow's setup-dotnet action. The push filter and manifest each exclude eight paths. The three non-build additions in dev.jsonc complement the classifier defaults.
- Ganda's parity update and timewarp-architecture's redundant build path removal follow when those repositories adopt the new DevCli. No release on this task.

## Results

Pull requests that change only a local GitHub action now require a build and tests, even when a repository excludes all of `.github/**`. A regression test compares the workflow's push exclusions with the green-key manifest so a change to either list cannot silently cause CI to skip a build.

### How to validate

- Smoke — Run `./bin/dev test tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs`.
- Expect — `.github/actions/setup-dotnet/action.yml` alone requires a build, adjacent `.github/actions-extra/` stays excluded, and the eight push exclusions match the manifest regardless of order.

### Review

- Round 1 (effort 1, roster: general), commit 720aab49b: no bugs, 2 open suggestions. The restated goal matches the task.
- M1: the packaged DevCli readme still says local actions skip the build. M2: the changelog and migration notes do not mention the new default.
- Fix pass 2 addressed M1 in the packaged readme and M2 in the Unreleased changelog and migration notes. See `review/round-1/`.
- Round 2 (effort 1, roster: general), commit 4ebc225be: M1 and M2 fixed, no new findings.
- Final counts: 2 suggestions fixed, 0 open, 0 wontfix. Disposition: clean. See `review/round-2/`.

### Gates

- `./bin/dev build` passed.
- `pull-request-build-01-classifier.cs` passed 24/24 in the smoke command.
- `green-key-01-rules.cs` initially hit TWA0053 and IDE0305. After correcting the test, `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 21/21.
- `ganda repo audit --fix` passed with 48 checks passed, 0 failures and 2 warnings. The task store could not be read for one live task and written-paths reported 104 unmatched paths.

### Fix pass 2 gates

- `./bin/dev build` passed. The readme in the locally built DevCli package matched the corrected source byte for byte.
- `pull-request-build-01-classifier.cs` passed in the smoke command, including the local actions case.
- `green-key-01-rules.cs` passed 21/21 in the same command, including the workflow exclusion comparison.
- `ganda repo audit --fix` initially rejected the 503-line migration notes. Moving the existing XML example inline restored the 500-line limit. The rerun passed with 47 checks passed, 0 failures and 3 warnings concerning task 672's live walk, a task store read and 104 unmatched paths.
