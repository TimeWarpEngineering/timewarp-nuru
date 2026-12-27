# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a393e6ff900557ad5a6eae7b12a3b38b6f3b5e58..17cfb1b0daf3b8d1da647230ccbdf33646cce6e2
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/user/features/agent-invocation.md:36

Opportunity (documentation drift caused by this change). The page says `TimeWarp.Nuru.Search` "indexes `endpoints` and leaves `invocation` in the stored capabilities document". Trigger (produced): this change deletes `capabilities_json` and `RawJson`, so no capabilities document is stored any more. Impact: a reader is told that `invocation` can be found in the index database, and it cannot. Fix: say that the search tool indexes only the endpoint pattern, description and group path, and does not store `invocation` or copy it onto search results. Recurrence: none proposed; this is a single prose sentence.

### M2 — Severity: nit — Status: open

- Location: changelog.md:8

Opportunity (missing user documentation). `[Unreleased]` has no entry for this change, and the search readme does not describe the refresh. Trigger (produced): a user upgrades `TimeWarp.Nuru.Search`. The first command drops every indexed CLI, and `index rebuild --all` then prints "No CLIs currently indexed". Impact: the reset looks like data loss, and only the task's work.md explains it. Fix: (1) add a changelog entry saying that the old index is discarded once and tools must be indexed again with `index rebuild --cli <path>` or `search --cli <executable>`, that `search --cli` now refreshes a CLI whose executable is newer than its index entry, and that the public `IndexCliAsync` parameter `capabilitiesJson`, `CliCapabilities.RawJson` and `SearchResult.EndpointCapability` are removed and `CliInfo.IndexedAt` is now a `DateTimeOffset`; (2) add one sentence about the refresh after `source/timewarp-nuru-search/readme.md:30`; (3) change "or version changed" at `skills/tw-cli-search/SKILL.md:49` to say that the executable is newer than its index entry, because the version is not what is compared. Recurrence: none proposed.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-search/endpoints/search-query.cs:97

Violation, constructed. A refresh leaves the old entry behind when the upgraded executable reports a different app name. Trigger (constructed): a CLI indexed as `probe` is upgraded in place to a build named `probe2`; I found no org CLI that does this. `IndexCliAsync` writes only the `probe2` row, so the `probe` row keeps its old time and endpoints. Impact: `search --cli probe` runs the executable again on every search and still shows the old endpoints. Fix: when the returned name differs from the matched `cliInfo.Name`, clear the old name after indexing the new one. Recurrence: a test in search-07-cli-key.cs that upgrades the fake CLI to a new name. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full branch diff against master, the current search services and endpoints, all five changed test files, the task card, work.md, and the docs and skills that mention the search tool.

RR-hosts-03: `GetCapabilitiesAsync` catches `Win32Exception` from the process start, logs a warning and returns null. Both callers already treat null as a failure for that CLI. One test calls the client directly with a missing program, and the rebuild test puts a missing entry before a working one.

RR-hosts-04: the time is written and parsed as `DateTimeOffset`, and the list prints `UtcDateTime`. The freshness check compares a UTC file time with that value, so the local zone does not matter.

RR-hosts-06: both deletes run in one transaction and the Open Question is gone. The rollback test uses a trigger that makes the second delete fail, so it would fail without the transaction.

RR-hosts-13: both columns, the JSON context, `RawJson`, `EndpointCapability` on results and the `cli_path` migration are removed, with no code references left. The schema version check, the drop and the create share one transaction.

RR-hosts-14: `EnsureCliIndexedAsync` refreshes each matched CLI whose executable is newer. An end-to-end test covers the unchanged and the upgraded case. A missing executable keeps its cached results. A newer executable that fails to report capabilities ends the search with an error.

Test changes: the two deleted tests covered the removed JSON format and the removed endpoint kind on results. The migration test now expects the old index to be discarded, which the card asks for. None of these weakens a check silently.

Targeted checks: (1) a throwaway runfile calling `File.GetLastWriteTimeUtc` on a symbolic link, to see whether the refresh follows links. It reads the link's own time. The linked .NET tools on this machine point into versioned folders, so an update should replace the link, and I raised no finding. (2) A Python sqlite3 script that built the old tables, full-text table and insert/delete triggers with foreign keys on, then ran the same drop statements in a transaction, because the migration test creates only the `clis` table. The drop succeeded and the version was set to 1.

Conclusion: the code is correct for the card's scope. M1 and M2 are open documentation findings. M3 is constructed and recorded as wontfix.
