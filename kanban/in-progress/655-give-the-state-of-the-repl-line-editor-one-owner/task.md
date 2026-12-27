# Give the state of the REPL line editor one owner

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-repl-02:** Editing keys can crash the REPL or change the wrong text, because each handler resets shared state by hand.
- [ ] **RR-repl-07:** Cut text and insert mode are lost at every prompt.
- [ ] **RR-repl-13:** Constructed: Alt+. drops empty arguments and splits values that contain a space.

## What to do

- The dispatch loop records the kind of the last command as a closed enum and clears everything else before the next handler runs.
- Build one reader per session, and reset only the state of the line (repl-07). Cut text and insert mode then survive a prompt.
- For Alt+., use `CommandLineParser.Parse`, and quote the inserted value when it needs it (repl-13). Leave the backslash rule alone. A test
  pins it.
- **Done when** a property test with random keys never throws and never moves the cursor outside the text.

## Findings

### RR-repl-02

- **Where:** `reader.cs:49-71`; `repl/input/kill-ring.cs:208-212`; `reader.selection.cs:199-219`;
`repl/input/tab-completion-handler.cs:49-53`; `reader.search.cs:146-160`; `reader.yank-arg.cs:25-29`; `:56-60`; `:119-129`;
`repl/repl-session.cs:241`
- **Fix:** give the state one owner. The dispatch loop sets the kind of the last command, as a closed enum, and clears everything else
  before it calls the next handler. A Ramani machine over the same kinds would also name the refused cases, such as "Alt+Y when the
  last command was not a yank".

### RR-repl-07

- **Where:** `repl/repl-session.cs:225-253`; `reader.cs:179-185`
- **Fix:** build one reader per session, and reset only the per-line state in `ReadLineAsync`. Delete the reader's `History.Add`.

### RR-repl-13

- **Where:** `reader.yank-arg.cs:136-218`; `repl/command-line-parser.cs:16-96`
- **Fix:** delete `ParseHistoryArguments` (83 lines), call `CommandLineParser.Parse`, and quote the result when it needs it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T3 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
