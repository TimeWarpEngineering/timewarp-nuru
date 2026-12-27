## Goal (implementer restatement)

- Stop writing the GitHub token to NuGet.Config.
- RR-devcli-03: dev doctor --fix writes the GitHub token to a clear-text file, for a reason that is not true on every machine.
- Confirm first: devcli-03. The Design says gh already keeps the token on disk, which is false on this machine.
- No. Delete the token part of the fix, and print the command. The person uses a token with `read:packages` only.
- Yes. `dev doctor` asks for the GitHub Packages feed only in repositories that declare it.
- Follow task 723. Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Task 723 landed in dde25e8e7. Confirmed that the source check still resolves a GitHub token and passes it to dotnet with --store-password-in-clear-text off Windows. The Design assumes gh already stores it on disk, even though the resolver also accepts environment variables. No live token is needed to confirm this.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T16:10:14Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2dd6916f-4109-4ca6-ab9e-dbd6471e4bde, max-turns 80, artifacts verdict.json — 2026-12-27T16:12:19Z

## Results

`dev doctor --fix` no longer copies a GitHub token into NuGet.Config. When a declared feed is missing, the source check prints a manual command with placeholders and asks for a dedicated token with only `read:packages`. The guide explains clear-text storage off Windows. The existing checkout-specific guidance for cleared sources and the separate credential check remain in place.

### How to validate

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs` passed all 17 tests.
- Smoke with the test's temporary checkout declaring GitHub Packages and no user config. Run the source check and invoke its fix.
- Expect a NeedsHuman warning with the source command, placeholders and scope guidance. No config is created. An existing config masked by a checkout clear remains unchanged. Undeclared feeds skip both checks.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices covering task 716, a live-task store read failure and 32 unmatched paths.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed at 8f821589b. Outcome: accepted-exceptions, 0 open.
- Counts: 0 bugs, 0 suggestions, 2 nits (both wontfix).
- M1 (nit, wontfix): the printed command fails when the user NuGet.Config does not exist. Constructed trigger: any `dotnet restore` creates that file, and building `./bin/dev` runs one.
- M2 (nit, wontfix): the `NeedsHuman` descriptions do not list a remedy that needs a secret from the person. The rule itself, that `--fix` never runs it, still holds.
- The goal restatement matches the task; no misread. Files: `review/review-framework.md`, `review/round-1/`.

## Review

- Round 1: Done
