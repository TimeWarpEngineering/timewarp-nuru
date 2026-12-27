# Start a new server when a library of the app changed

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-hosts-01:** A rebuilt app keeps using the old server when only a library changed.

## What to do

- Add the write times of the app's own assemblies to the build id. The entry file is enough for a single-file app.

## Findings

### RR-hosts-01

- **Where:** `timewarp-nuru-daemon/nuru-daemon-paths.cs:178-188`, `:199-207`;
`timewarp-nuru-daemon/nuru-daemon-options.cs:6-8`
- **Fix:** add the write times of the app's own assemblies to the id. The files of `TRUSTED_PLATFORM_ASSEMBLIES` under
  `AppContext.BaseDirectory` give that list. For a native or single-file app the list is empty and the entry file is
  enough.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T10 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
