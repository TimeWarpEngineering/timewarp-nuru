# Fix three faults in the CI pipeline

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-ci-tool-04:** dev workflow finds the repository root in its own way, and fails in a subfolder.
- [ ] **RR-ci-tool-06:** One failed API call while old artifacts are pruned turns a green master run red.
- [ ] **RR-ci-tool-12:** The local pipeline leaves out a check that CI requires.

## What to do

- Find the repository root with `Git.FindRoot()`, and correct the Design text beside it.
- Add `continue-on-error` to the step that prunes old artifacts.
- Run the DevCli consumer check inside the samples stage, and delete the separate YAML step.

## Findings

### RR-ci-tool-04

- **Where:** `dc/endpoints/workflow-command.verification.cs:19-21`; `:197-206`; `:44-61`
- **Fix:** use `Git.FindRoot()` and delete the method. Also delete `ReadPropsVersion`
  (`workflow-command.attestation.cs:94-105`), a second copy of `PropsVersionReader`, which was written so that all gates agree on the version.

### RR-ci-tool-06

- **Where:** `wf.yml:488-514`; compare `:516-519`
- **Fix:** `continue-on-error: true`. The seven-day retention is already the fallback.

### RR-ci-tool-12

- **Where:** `wf.yml:316-324`; `dc/endpoints/workflow-command.cs:1-4`
- **Fix:** run the check inside the samples stage, and delete the YAML step.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T14 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
