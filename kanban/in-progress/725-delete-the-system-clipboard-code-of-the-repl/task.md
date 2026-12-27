# Delete the system clipboard code of the REPL

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- The system clipboard code is deleted. Pasting is left to the terminal.
- `TimeWarp.Nuru` keeps its reference to Amuru, because `capability-search.cs` uses it (decided 2026-12-28).

## Checklist

- [x] **RR-repl-08:** Paste with Ctrl+V does not try the Wayland clipboard.

## What to do

- **If deleted:** Ctrl+V goes too, and the text for cut and copy says that they stay inside the REPL. The reference to Amuru
  stays.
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

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
If it parked at the evidence gate although a screenshot exists: the `covers` clause in `evidence/readme.md` counts only when every name in it is a file or route this change adds or modifies. Remove the names of deleted files from it. The page with route "/" is `evidence/page.png`.
If origin/master already took a package update that blocks this branch, merge master and take its pins and its edits. Do not solve the update a second time.
In a `covers` clause, write a file name that contains dots with its extension, for example `TimeWarp.State.Plus.lib.module.js`.
```

2026-12-27

```text
The decision this card was blocked on is made and now written in task.md (2026-12-28): TimeWarp.Nuru keeps its reference to Amuru because capability-search.cs uses it. Do not replace the search's process execution. The clipboard removal is implemented and verified; finish the card.
```
