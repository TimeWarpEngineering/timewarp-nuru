# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 17cfb1b0daf3b8d1da647230ccbdf33646cce6e2..e117a5d9c4144c9116623a9efa30e8b382c26fbe
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/agent-invocation.md:36

Opportunity (documentation drift caused by this change). The page said the search tool keeps `invocation` in a stored capabilities document, which this task deleted. Fixed in 1069d891f: the page now says `TimeWarp.Nuru.Search` indexes only each endpoint's pattern, description and group path, and does not store `invocation` or include it in search results. This matches the `endpoints` table and `SearchResult` in search-index.cs.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: changelog.md:77

Opportunity (missing user documentation). The changelog, readme and skill did not explain the one-time index reset or the automatic refresh. Fixed in 1069d891f: the changelog covers the reset, the commands that index tools again, the empty `index rebuild --all` case, the refresh and the public API changes. The readme (line 31) and skills/tw-cli-search/SKILL.md (line 49) describe the comparison of executable time with index time. Each statement matches the code.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-search/endpoints/search-query.cs:97

Violation, constructed. A refresh leaves the old entry behind when the upgraded executable reports a different app name. Trigger (constructed): a CLI indexed as `probe` is upgraded in place to a build named `probe2`; round 1 found no org CLI that does this. Impact: `search --cli probe` runs the executable again on every search and still shows the old endpoints. Fix: when the returned name differs from the matched `cliInfo.Name`, clear the old name after indexing the new one. Recurrence: a test in search-07-cli-key.cs that upgrades the fake CLI to a new name. Wontfix rationale: constructed trigger, recorded once; does not block. `nuru index clear --cli <old name>` removes the old entry.

## Reviewer summary

Round 2 review of task 664 at e117a5d9c. No finding is open, so the review is done. The disposition is accepted-exceptions because M3 stays a recorded nit.

The fix pass since round 1 changes documentation only: the changelog, the agent invocation guide, the search readme and the search skill. No code or tests changed.

- M1 is fixed. The invocation guide now says the search tool indexes only each endpoint's pattern, description and group path, and does not store `invocation`.
- M2 is fixed. The changelog explains the one-time index reset, how to index tools again, the automatic refresh and the public API changes. The readme and the skill describe the file time check.
- M3 stays wontfix. It needs a CLI that changes its app name when it is upgraded in place, and round 1 found no org CLI that does this.

I read the search code to check each new statement, and they all match it. I found no new issues. The implementer's restatement matches the task, so there is no misread to record.

I ran no build, tests or audit. The implementer's record for the fix pass lists a passing build, 8 passing tests in search-07-cli-key.cs and a clean audit, which is enough for a documentation change. The full CI test assembly is not in the record and is left to CI.

I added a review disposition section to the Results in work.md and wrote review/disposition.md. Both are left unstaged for the host.

The remaining risk is unchanged from round 1. The refresh compares file times, so it can miss a change to a separate DLL, an install that keeps an older file time, or a changed target behind an unchanged symbolic link.
