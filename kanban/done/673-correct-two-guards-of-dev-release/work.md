## Session

- Implementation 01a2b5fe-11a5-72b0-ad14-5baaf243696d (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:40:13Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d681a2f8-23b9-4f1f-8519-d6b444a1bba5, max-turns 80, artifacts verdict.json — 2026-12-27T05:41:58Z

## Goal (implementer restatement)

- Correct two guards of `dev release`.
- RR-devcli-08: After an interrupted release, the tag guard gives the wrong advice.
- Give a tag that exists only on this machine its own reason and its own command (`git tag -d`).
- RR-devcli-09: Constructed: a failed git status reads as a clean tree.
- Refuse to release when `git status` fails on a nonzero exit code.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Confirmed that tag cleanup only runs after a failed push, all tag conflicts share recovery advice, and the working tree check receives only stdout.

## Results

`dev release` now stops when `git status` fails, even with empty output, and reports the exit code. If an interrupted release left a tag only on this machine, the refusal shows how to remove it with `git tag -d <tag>` and retry. Tags on origin retain the existing recovery advice.

### Review disposition

- Round 1, effort 1, roster `general`: `accepted-exceptions`, 0 open.
- Counts: bug 0, suggestion 0, nit 1 (`wontfix`).
- M1 (nit, `wontfix`): the `git status` refusal reports the exit code but not git's stderr. Constructed trigger, recorded once.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.

### How to validate

- Smoke with `./bin/dev test tests/timewarp-nuru-tests/devcli/release-01-guard-matrix.cs` — all 38 tests passed.
- Expect exit 128 with empty output to fail the clean-tree check. Only the local-only case should suggest `git tag -d v1.0.0`. No release is needed.
- `./bin/dev build` passed.
- `ganda repo audit --fix` passed with 48 checks and zero failures. Two warnings remained (`task-live-dead-end` could not read the store for one live task and `written-paths` found 104 unmatched paths).
