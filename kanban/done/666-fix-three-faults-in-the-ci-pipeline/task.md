# Fix three faults in the CI pipeline

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-ci-tool-04:** dev workflow finds the repository root in its own way, and fails in a subfolder.
- [x] **RR-ci-tool-06:** One failed API call while old artifacts are pruned turns a green master run red.
- [x] **RR-ci-tool-12:** The local pipeline leaves out a check that CI requires.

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

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
