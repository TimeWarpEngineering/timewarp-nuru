## Session

- Implementation by Codex in the task 712 claim, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:38:39Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 60c724e7-eafc-4945-a40d-23a7ce247815, max-turns 120, artifacts verdict.json — 2026-12-27T13:40:47Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:48:12Z

## Goal (implementer restatement)

- Ship the green-key code from DevCli.
- RR-ci-tool-10: Four repositories have their own green-key code.
- Ship the ledger from DevCli, with the excluded paths as configuration.
- T58 ships it from DevCli. T59 is one task in each of the three repositories.
- Do RR-ci-tool-01 and RR-ci-tool-09 first, so that the shared version is the small, correct one.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- M1. Reject empty prefixes and prefixes without a trailing slash at construction and test the diagnostic.
- M2. Correct the shared manifest and runner image regions.
- M3. Reinstall the CLI and record the compile result.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

Round 1 fixes address M1 with a validated, read-only prefix snapshot, M2 with corrected input selection and runner documentation, and M3 with the CLI compile below.

Task 665 completed both prerequisites. Before the move, the nine green-key services lived under tools/dev-cli/services and GreenKeyManifest hardcoded Nuru's path lists.

## Results

DevCli now ships the green-key ledger as opt-in source under content/any/green-key. Consumers pass directory prefixes and exact file exclusions through GreenKeyPaths. Construction rejects empty prefixes and prefixes missing a trailing slash. Nuru uses the shared ledger with its existing workflow exclusions and retains the pinned v1 key. The other repositories adopt it in T59. No release was cut.

### Review disposition

- Disposition: `clean`. Two rounds, roster `general` (effort 2, then effort 1).
- Final counts: 0 open, 3 fixed (1 suggestion M1, 2 nits M2 and M3), 0 wontfix. No misread of the task was found.
- Trail: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after correcting CA2208 and CA1859 in the prefix validator. Expect the updated CLI in bin/dev.
- Smoke with `./bin/dev build`. Passed. The DevCli nupkg contains all ten green-key sources, verified with `unzip -Z1`.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 23/23. Expect the pinned manifest and digest, paths-ignore parity, independent consumer exclusions and an ArgumentException identifying each malformed prefix.
- `dotnet run --project tests/devcli-consumer-check/devcli-consumer-check.csproj -- --help` passed. Expect CLI help after compiling the opt-in ledger and sample call under consumer analyzers. The consumer example has no JARIBU_MULTI guard and is compiled as part of the project.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices on the fix pass. Notices concern live task 713, a task store read and unmatched written paths.
