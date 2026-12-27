# Make shell completion offer and insert the right values

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-emit-01:** Completion offers commands the app cannot route.
- [x] **RR-x-02:** Shell completion completes the last word on the line, not the word at the cursor.
- [x] **RR-repl-12:** Constructed: shell completion inserts values with spaces or colons wrongly.

## What to do

- Remove the unfiltered endpoint list from both completion emitters.
- Cut the word list at the cursor once, at the start of the emitted method. Then send the real cursor position from PowerShell. x-02 was
  found by reading only, so start with a failing test.
- Quote values with spaces in bash and PowerShell, and handle colons in bash.
- **Done when** tests cover a filtered app, a cursor on a middle word, and values with a space and a colon.

## Findings

### RR-emit-01

- **Where:** `emitters/interceptor-emitter.scaffold.cs:193`, `:199`; `emitters/repl-emitter.cs:33`;
`emitters/completion-emitter.cs:30`
- **Fix:** delete the `endpoints` parameter from both emitters and read only the app's routes.

### RR-x-02

- **Where:** `G/emitters/completion-emitter.cs:80-85`, `:134`;
  `source/timewarp-nuru/completion/completion/templates/pwsh-completion-dynamic.ps1:8-12`.
- **Fix:** cut the word list at the cursor once, at the start of the emitted method. That corrects bash and zsh. Then
  report the real cursor position from the PowerShell template. The single provider in RR-repl-14 is the wider fix.

### RR-repl-12

- **Where:** `completion/completion/templates/bash-completion-dynamic.sh:38-47`;
`completion/completion/templates/pwsh-completion-dynamic.ps1:39-45`
- **Fix:** in bash, quote with `printf %q` and remove the part before the colon, as `__ltrim_colon_completions` does. In PowerShell, quote
  values that have spaces, and return an empty result for `:4`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T7 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
