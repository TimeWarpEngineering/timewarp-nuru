# Bind the keys that Linux really sends

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-repl-04:** Several default shortcuts cannot be typed on Linux.
- [x] **RR-repl-03:** Ctrl+Z suspends the app, although every profile binds it to Undo.

## What to do

- **Confirm first:** the key codes that .NET reports for Ctrl+J, Ctrl+_, Ctrl+H and Alt with punctuation, in a pseudo-terminal.
- Bind `(D7, Control)` to undo. Bind `(Enter, Control)` to accept in the binding table and in `GetExitKeys`. Move the Alt actions to
  chords that have a key code.
- **Confirm the Ctrl+Z fix before writing it.** The proposal is to leave Ctrl+Z unbound on Unix and say so in the profile Design, because
  Ctrl+_ then does the undo. Ignoring the suspend signal does not work: the terminal discards the key. The round 2 challenger rejected
  the proposal, because the process still stops and the profile Design chose Undo for that key. The other way is to turn the
  terminal's signal keys off while the reader waits, but Ctrl+C then arrives as a key too.
- **Done when** a pseudo-terminal test sends the bytes of each documented chord and the documented action runs.

## Findings

### RR-repl-04

- **Where:** `repl/key-bindings/default-key-binding-profile.cs:9`; `:31`; `:53-54`; `:75`; `:99`;
`emacs-key-binding-profile.cs:32`; `:46-47`; `:67`; `:89`; `reader.cs:21`
- **Fix:** bind `(D7, Control)` to undo, and `(Enter, Control)` to accept in the binding table **and** in `GetExitKeys`. Move the Alt actions to chords that have a key code. Correct the Oem7 sentence.

### RR-repl-03

- **Where:** `repl/repl-session.cs:361-381`; `reader.selection.cs:110-127`; `repl/key-bindings/default-key-binding-profile.cs:114`;
`emacs-key-binding-profile.cs:104`; `vi-key-binding-profile.cs:95`; `vscode-key-binding-profile.cs:92`
- **Fix:** The challenger wrote: "ignore `SIGTSTP` while the session runs so the existing `(Z, Control)` binding runs". That does not work. **Checked here** in a pseudo-terminal: with the signal ignored, the terminal discards the key and the program reads nothing. The key arrives only when the terminal's signal keys are off.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-repl-04, RR-repl-03. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T6 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
