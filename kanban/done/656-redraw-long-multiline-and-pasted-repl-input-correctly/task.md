# Redraw long, multiline and pasted REPL input correctly

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 655

## Checklist

- [x] **RR-repl-01:** Typing past the terminal width repeats the line when the prompt is on the bottom row.
- [x] **RR-repl-10:** Constructed: multiline editing draws over the screen, and history splits the entry.
- [x] **RR-repl-16:** Pasted text is redrawn in full for each character.

## What to do

- Work out how many rows scrolled and move the start row by that number. Use the same redraw for search.
- Delete multiline editing if possible. No org app can reach it by default. If it stays, draw it with the same layout and escape line
  breaks in the history file.
- Draw pasted text once, not once per character. The timings in the repl-16 text are a hypothesis, so measure before and after.
- **Done when** a test terminal that scrolls shows one copy of a line longer than the screen is wide.

## Findings

### RR-repl-01

- **Where:** `reader.cs:289-305`; `reader.cs:321-332`; `repl/input/wrapped-line-layout.cs:35-41`; `reader.cs:170-188`;
`reader.search.cs:217-236`
- **Fix:** after writing the text, work out how many rows scrolled and move the start row up by that number. Moving the cursor
  relative to where it is also works. On Enter, move to the last row of the input before the newline. Use the same redraw for search.

### RR-repl-10

- **Where:** `reader.multiline.cs:62-108`; `reader.cs:24-25`; `:170-188`; `repl/repl-history.cs:53-60`; `:239-242`
- **Fix:** either delete multiline editing, which no org app can reach by default, or draw both modes with one layout that counts rows from the
  text. If it stays, escape newlines in the history file and add `RegexOptions.Singleline`.

### RR-repl-16

- **Where:** `reader.cs:214-269`
- **Fix:** while `KeyAvailable` is true and the key is plain text, add it to the buffer and skip the redraw. Draw once at the end.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T4 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
