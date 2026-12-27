# Delete the system clipboard code of the REPL

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- The system clipboard code is deleted. Pasting is left to the terminal.

## Checklist

- [ ] **RR-repl-08:** Paste with Ctrl+V does not try the Wayland clipboard.

## What to do

- **If deleted:** Ctrl+V goes too, and the text for cut and copy says that they stay inside the REPL. `TimeWarp.Nuru` then drops its
  reference to Amuru.
- **If kept:** use `wl-paste` and `wl-copy` first when `WAYLAND_DISPLAY` is set, and try `pwsh` last on Linux.

## Findings

### RR-repl-08

- **Where:** `reader.clipboard.cs:114-209`; `:236`
- **Fix:** needs a Design change; see Open decisions.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T74 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
