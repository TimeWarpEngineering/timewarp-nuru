## Goal (implementer restatement)

- `dev doctor` asks for the GitHub Packages feed only in repositories that declare it.
- Confirm first that RR-devcli-04 still holds at the source and credential checks and in the doctor Design.
- Run both checks only when `PackageFeedsResolver` returns GitHub Packages or the checkout's `nuget.config` lists the feed.
- Correct the Design sentence about missing credentials.
- Change only what this card names. Stop before a release.
- Explain when both GitHub Packages checks apply in the doctor guide and command summary (M1).

## Session

Confirmed RR-devcli-04 against the claimed tree. Both checks run unconditionally and the Design explicitly describes failing even for nuget.org alone. The card approves changing that behavior.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:40:28Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2ac98989-2673-4c1b-8ed6-cfb732eabe51, max-turns 80, artifacts verdict.json — 2026-12-27T15:42:05Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T15:43:51Z

## Results

`dev doctor` now checks the TimeWarp GitHub Packages source and credential only when the checkout declares the feed in `checkVersionConfig.feeds` or its own NuGet sources. A user-level source alone leaves both checks passing as not applicable, with no token lookup or automatic fix. Declared feeds retain the existing source and credential remedies.

### How to validate

- Smoke — Run the focused test file below against its temporary checkouts.
- Expect — Default feeds pass both checks as not applicable with or without a checkout clear. A declared publishing feed still warns on a missing source. A checkout source added after a clear uses the stored credential.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs` passed all 18 tests after correcting TWA0023 names and removing a redundant inline comment flagged by TWA0053.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report noted a concurrent task 716, a task store read failure and 32 unmatched written paths.

- M1 documentation fix — `./bin/dev doctor --only nuget` passed both checks as not applicable in timewarp-nuru, as the updated guide and README describe. No test file changed or was requested for this fix.
- M1 `ganda repo audit --fix` passed 47 checks with 0 failures and the same 3 warnings.

### Review disposition

- Accepted exceptions after 2 rounds, effort 1, roster `general`. Final counts: 0 open, 1 fixed (M1, suggestion), 1 wontfix (M2, nit).
- M1 fixed in e6acf2212: the doctor guide and the DevCli readme say when both checks apply, and the wrong timewarp-nuru example is gone.
- M2 wontfix, decided by the reviewer: an invalid `checkVersionConfig.feeds` value reads as not applicable in doctor. The trigger is constructed, and `dev check-version` and `dev release` still refuse the value.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md` (written by the host).

## Review

- Round 1: Blocked — open M1
- Round 2: Done
