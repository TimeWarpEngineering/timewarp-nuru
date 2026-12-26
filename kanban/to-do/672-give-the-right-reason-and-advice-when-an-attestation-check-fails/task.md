# Give the right reason and advice when an attestation check fails

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-devcli-07:** A failed fetch of the attestation notes is reported as a missing attestation.
- [ ] **RR-ci-tool-02:** On a pull request, the attestation warning gives advice that cannot work.

## What to do

- **Confirm first:** ci-tool-02. On a pull request, the warning tells the author to attest master, which attests a different tree.
- Add a `FetchFailed` status with the first line of the git error and the advice to try again.
- On a pull request, leave out the two sentences of advice. Both texts are in DevCli, so every consumer gets the fix.

## Findings

### RR-devcli-07

- **Where:** `services/attestation-verify-runner.cs:55-65`; `:92-101`; `services/release-attestation-guard.cs:98-101`
- **Fix:** add a `FetchFailed` status that carries the first line of the git error, with the remedy to try again. A closed status is
  better than a detail string, because the remedy is chosen by status.

### RR-ci-tool-02

- **Where:** `dc/endpoints/workflow-command.cs:324-346`; `dc/endpoints/workflow-command.verification.cs:120-169`;
`.tools/timewarp/dev-cli/dev.jsonc:17-30`
- **Fix:** on a pull request, leave out both sentences. The text is now in DevCli (`release-pipeline.gates.cs:274-282`, `attestation-verify-runner.cs:171-172`), so the fix reaches every consumer.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-ci-tool-02. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T20 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
