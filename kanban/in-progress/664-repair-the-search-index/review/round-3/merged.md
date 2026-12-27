# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a393e6ff900557ad5a6eae7b12a3b38b6f3b5e58..ce00b7f67b62031efe13ff69c050018ec61ea193
- Round: 3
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

Opportunity (documentation drift caused by this change). The page said the search tool keeps `invocation` in a stored capabilities document, which this task deleted. Fixed in 1069d891f: the page now says `TimeWarp.Nuru.Search` indexes only each endpoint's pattern, description and group path, and does not store `invocation`. The file has not changed since round 2.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: changelog.md:79

Opportunity (missing user documentation). The changelog, readme and skill did not explain the one-time index reset or the automatic refresh. Fixed in 1069d891f. Commit 1d7d55a38 only moved the two changelog entries lower in Unreleased → Changed, with their text unchanged.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-search/endpoints/search-query.cs:97

Violation, constructed. A refresh leaves the old entry behind when the upgraded executable reports a different app name. Trigger (constructed): a CLI indexed as `probe` is upgraded in place to a build named `probe2`; round 1 found no org CLI that does this. Impact: `search --cli probe` runs the executable again on every search and still shows the old endpoints. Fix: when the returned name differs from the matched `cliInfo.Name`, clear the old name after indexing the new one. Recurrence: a test in search-07-cli-key.cs that upgrades the fake CLI to a new name. Wontfix rationale: constructed trigger, recorded once; does not block. `nuru index clear --cli <old name>` removes the old entry.

## Reviewer summary

Round 3 review of task 664 at ce00b7f67. No finding is open, so the review is done. The disposition stays accepted-exceptions because M3 is a recorded nit.

Since round 2, the only change outside the kanban folder is in changelog.md. The two search entries moved a few lines down within Unreleased → Changed, with their text unchanged. No code, tests or other docs changed.

- M1 and M2 stay fixed.
- M3 stays wontfix, because it needs a CLI that changes its app name when it is upgraded in place.
- I found no new issues. The implementer's restatement matches the task, so there is no misread to record.

I ran no build, tests or audit. The implementer's record for this pass lists a passing build, five passing search test files and an audit with no failures. The full CI run on the earlier commit df3ca9ebc also passed, and only the changelog and the task's kanban files have changed since then.

Before merging: GitHub currently shows PR #494 as conflicting, and no CI checks are reported for its pushed commit 1d7d55a38. The conflict is only in this task's work.md, which master also holds a copy of. A trial merge of the local commit ce00b7f67 with master at d3fc60099 is clean, so pushing the landed kanban files should clear it. My edits to work.md and review/disposition.md must reach both master and the branch, or the same conflict returns. CI still has to run on the new commit.

I updated the review disposition in work.md and review/disposition.md for round 3 and left both unstaged for the host.
