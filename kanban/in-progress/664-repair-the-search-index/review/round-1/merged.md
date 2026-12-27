# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a393e6ff900557ad5a6eae7b12a3b38b6f3b5e58..17cfb1b0daf3b8d1da647230ccbdf33646cce6e2
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/agent-invocation.md:36

Opportunity (documentation drift caused by this change). The page says `TimeWarp.Nuru.Search` "indexes `endpoints` and leaves `invocation` in the stored capabilities document". Trigger (produced): this change deletes `capabilities_json` and `RawJson`, so no capabilities document is stored any more. Impact: a reader is told that `invocation` can be found in the index database, and it cannot. Fix: say that the search tool indexes only the endpoint pattern, description and group path, and does not store `invocation` or copy it onto search results. Recurrence: none proposed; this is a single prose sentence.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: changelog.md:8

Opportunity (missing user documentation). `[Unreleased]` has no entry for this change, and the search readme does not describe the refresh. Trigger (produced): a user upgrades `TimeWarp.Nuru.Search`. The first command drops every indexed CLI, and `index rebuild --all` then prints "No CLIs currently indexed". Impact: the reset looks like data loss, and only the task's work.md explains it. Fix: (1) add a changelog entry saying that the old index is discarded once and tools must be indexed again with `index rebuild --cli <path>` or `search --cli <executable>`, that `search --cli` now refreshes a CLI whose executable is newer than its index entry, and that the public `IndexCliAsync` parameter `capabilitiesJson`, `CliCapabilities.RawJson` and `SearchResult.EndpointCapability` are removed and `CliInfo.IndexedAt` is now a `DateTimeOffset`; (2) add one sentence about the refresh after `source/timewarp-nuru-search/readme.md:30`; (3) change "or version changed" at `skills/tw-cli-search/SKILL.md:49` to say that the executable is newer than its index entry, because the version is not what is compared. Recurrence: none proposed.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-search/endpoints/search-query.cs:97

Violation, constructed. A refresh leaves the old entry behind when the upgraded executable reports a different app name. Trigger (constructed): a CLI indexed as `probe` is upgraded in place to a build named `probe2`; I found no org CLI that does this. `IndexCliAsync` writes only the `probe2` row, so the `probe` row keeps its old time and endpoints. Impact: `search --cli probe` runs the executable again on every search and still shows the old endpoints. Fix: when the returned name differs from the matched `cliInfo.Name`, clear the old name after indexing the new one. Recurrence: a test in search-07-cli-key.cs that upgrades the fake CLI to a new name. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 review of task 664 at 17cfb1b0d. The code fixes all five findings the card names, and I found no bugs in it that hold up the walk. Two small documentation findings are open, so this round asks for a fix pass.

What the change does:
- A program that cannot start now counts as "no result", so `index rebuild --all` continues.
- Index times keep their UTC offset, and `index list` prints real UTC.
- Clearing the index deletes both tables in one transaction, and a test forces the second delete to fail.
- Both JSON columns are gone, along with the code that used them. An index in the old format is dropped once and rebuilt.
- `search --cli` indexes a CLI again when its executable is newer than the index.

Open findings:
- M1: a user doc still says the search tool stores the full capabilities document.
- M2: the changelog and readme do not mention the one-time index reset or the automatic refresh.

M3 is a constructed case, a CLI that changes its app name in an upgrade. It is recorded as wontfix.

The implementer's restatement matches the task, so there is no misread to record. I did not run the build, tests or audit. The recorded Results cover the build, the five changed test files and the audit. The full CI test assembly is not in that record and is left to CI. I ran two targeted checks, described in the general axis.

Remaining risk: the refresh check compares file times, as the card specifies. It can miss a change to a separate DLL (noted in work.md), an install that keeps an older file time, or a changed target behind an unchanged symbolic link.

## Reviewer detail

fix pass needed for open findings M1, M2
