# Repair the search index

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-hosts-03:** One missing executable stops index rebuild --all.
- [x] **RR-hosts-04:** index list prints local time and labels it UTC.
- [x] **RR-hosts-06:** A crash during index clear leaves CLIs that look indexed but have no endpoints.
- [x] **RR-hosts-13:** The search index stores JSON that no command reads.
- [x] **RR-hosts-14:** The search index does not notice an upgraded CLI.

## What to do

- Treat a missing program as "no result" in `CapabilitiesClient`, so that `index rebuild --all` continues.
- Store the index time with its offset. Do this before the next step, which compares it.
- Index a CLI again when its file is newer than the index. Clear both tables in one transaction.
- Drop the two JSON columns that no command prints. The index is a cache and can be rebuilt.

## Findings

### RR-hosts-03

- **Where:** `timewarp-nuru-search/services/capabilities-client.cs:30-34`;
`timewarp-nuru-search/endpoints/index-rebuild-command.cs:67-79`
- **Fix:** catch `Win32Exception` in `GetCapabilitiesAsync`, log it and return null.

### RR-hosts-04

- **Where:** `timewarp-nuru-search/services/search-index.cs:297`; `timewarp-nuru-search/endpoints/index-list-query.cs:39`
- **Fix:** store the property as `DateTimeOffset`, or pass `RoundtripKind`.

### RR-hosts-06

- **Where:** `timewarp-nuru-search/services/search-index.cs:313-319`
- **Fix:** put both deletes in one transaction, and delete the Open Question.

### RR-hosts-13

- **Where:** `timewarp-nuru-search/services/search-index.cs:73`, `:84`, `:268`, `:361-371`;
`timewarp-nuru-search/services/search-index.query.cs:103-118`;
`timewarp-nuru-search/services/search-index-json-context.cs`
- **Fix:** delete both columns, the JSON context, the property and `RawJson`. The index is a cache, so an old database can
  be dropped and rebuilt, which also removes the `cli_path` migration.

### RR-hosts-14

- **Where:** `timewarp-nuru-search/endpoints/search-query.cs:91-99`; `timewarp-nuru-search/services/search-index.cs:180-232`
- **Fix:** in `EnsureCliIndexedAsync`, compare the executable's write time with `indexed_at` and index again when it is
  newer. RR-hosts-04 has to be fixed first. RR-hosts-01 shows the limit of this check for apps run from build output.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T12 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
```
