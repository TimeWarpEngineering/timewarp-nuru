# Build when a local GitHub action changes

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-devcli-06:** A pull request that changes only a local GitHub action skips build and test.
- [ ] **RR-ci-tool-11:** The list of paths that cannot break the build is kept in three places.

## What to do

- T18: let `.github/actions/` build by default in the classifier. Add a test that compares `paths-ignore` in the workflow with the
  manifest's list.
- T19: ganda holds the same list with a parity test, so it changes when it takes the new DevCli.
- timewarp-architecture lists the folder by hand and can delete that line when it takes the new version.

## Findings

### RR-devcli-06

- **Where:** `services/pull-request-build-classifier.cs:10-14`; `:76-78`; `:319-343`
- **Fix:** let `.github/actions` build by default, next to `.github/workflows`. Ganda's `WorkflowChangeFilter` holds the same list
  with a parity test, so change both. Then delete architecture's entry.

### RR-ci-tool-11

- **Where:** `wf.yml:17-25`; `dc/services/green-key-manifest.cs:31-45`; `.tools/timewarp/dev-cli/dev.jsonc:31-34`
- **Fix:** a test that reads `paths-ignore` from the workflow and compares it with the manifest's lists. GitHub needs the YAML copy, so it cannot
  be removed.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T18 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
