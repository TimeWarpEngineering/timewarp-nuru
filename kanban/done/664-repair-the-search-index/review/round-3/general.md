# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a393e6ff900557ad5a6eae7b12a3b38b6f3b5e58..ce00b7f67b62031efe13ff69c050018ec61ea193
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/agent-invocation.md:36

Opportunity (documentation drift caused by this change). The page said the search tool keeps `invocation` in a stored capabilities document, which this task deleted. Fixed in 1069d891f: the page now says `TimeWarp.Nuru.Search` indexes only each endpoint's pattern, description and group path, and does not store `invocation`. The file has not changed since round 2.

### M2 — Severity: nit — Status: fixed

- Location: changelog.md:79

Opportunity (missing user documentation). The changelog, readme and skill did not explain the one-time index reset or the automatic refresh. Fixed in 1069d891f. Commit 1d7d55a38 only moved the two changelog entries lower in Unreleased → Changed, with their text unchanged.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-search/endpoints/search-query.cs:97

Violation, constructed. A refresh leaves the old entry behind when the upgraded executable reports a different app name. Trigger (constructed): a CLI indexed as `probe` is upgraded in place to a build named `probe2`; round 1 found no org CLI that does this. Impact: `search --cli probe` runs the executable again on every search and still shows the old endpoints. Fix: when the returned name differs from the matched `cliInfo.Name`, clear the old name after indexing the new one. Recurrence: a test in search-07-cli-key.cs that upgrades the fake CLI to a new name. Wontfix rationale: constructed trigger, recorded once; does not block. `nuru index clear --cli <old name>` removes the old entry.

## Reviewer notes

Reviewed the delta from e117a5d9c to ce00b7f67. Outside the kanban folder it is one file, changelog.md, with two lines removed and the same two lines added lower in the same section.

- Changelog move: a three-way merge of changelog.md against origin/master d3fc60099 has no conflict. The result differs from master only by the two search entries, which confirms the claim in work.md.
- Whole-branch merge: a trial merge written to a temporary object store shows that the pushed commit 1d7d55a38 conflicts with master only in this task's work.md, which was added on both sides. The local commit ce00b7f67 merges cleanly.
- Upstream changes: master has not changed the search source, search tests, search skill or invocation guide since the merge base, so the earlier review of that code still applies.
- Recorded gates: work.md covers this pass with a build, five search test files and an audit. CI run 52055643403 passed on df3ca9ebc, including the build, test-multi, test-standalone and samples jobs. No code changed after that commit.

I ran no build or test command. Conclusion: M1 and M2 stay fixed, M3 stays wontfix, and there are no new findings.
