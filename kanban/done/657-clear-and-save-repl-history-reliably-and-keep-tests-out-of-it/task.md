# Clear and save REPL history reliably, and keep tests out of it

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-repl-05:** clear-history leaves the history in the file.
- [x] **RR-repl-06:** History is saved only on a normal exit, and the file is rewritten in place.
- [x] **RR-x-05:** Tests read and write the developer's real REPL history.

## What to do

- `clear-history` deletes the file as well.
- Append each command when it is accepted. Trim on load, and replace the file through a temporary name.
- Give tests one shared default that does not use the real history folder.
- **Done when** a killed process keeps its last command, a cleared history stays cleared, and a test run leaves `~/.nuru/history`
  unchanged.

## Findings

### RR-repl-05

- **Where:** `repl/repl-history.cs:80-83`; `:129-179`
- **Fix:** delete the file in `Clear`.

### RR-repl-06

- **Where:** `repl/repl-session.cs:84-94`; `repl/repl-history.cs:129-179`; `:222-249`
- **Fix:** append each command as it is accepted. Trim when loading, keep the last copy of a repeated command, and write the trimmed
  file under a temporary name and rename it.

### RR-x-05

- **Where:** `source/timewarp-nuru/repl/repl-history.cs:181-199`; 46 test files under `tests/`.
- **Fix:** one shared test default that turns persistence off or uses a temporary folder.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T5 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
