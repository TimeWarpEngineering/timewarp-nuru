# Turn the skipped tests back on

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 653
- 682

## Checklist

- [x] **RR-surface-10:** Tests are skipped for reasons that ended.

## What to do

- Enable the skipped tests whose reason ended, and delete the old comment in `repl-16-enum-completion.cs`.

## Findings

### RR-surface-10

- **Where:** `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs:132-145`; `:284-299`;
`tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs:58`; `:137`; `:217`; `:268`;
`tests/timewarp-nuru-tests/repl/repl-16-enum-completion.cs:9-16`
- **Fix:** enable the five tests, remove the rewrite, and delete the comment.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T63 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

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
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
If it parked at the evidence gate although a screenshot exists: the `covers` clause in `evidence/readme.md` counts only when every name in it is a file or route this change adds or modifies. Remove the names of deleted files from it. The page with route "/" is `evidence/page.png`.
If origin/master already took a package update that blocks this branch, merge master and take its pins and its edits. Do not solve the update a second time.
In a `covers` clause, write a file name that contains dots with its extension, for example `TimeWarp.State.Plus.lib.module.js`.

Card timewarp-nuru 725 only: decided on 2026-12-28 by the coordinating session that filed this card. TimeWarp.Nuru KEEPS its reference to Amuru, because capability search (`capability-search.cs`) uses it. The sentence "TimeWarp.Nuru then drops its reference to Amuru" in the card no longer applies. Do not replace the process execution of the search. The rest of the card is done: remove the Blocked section from work.md, record this decision there, and finish.
Card timewarp-nuru 726 only: the Amuru group stays, and its reason is capability search.
```
