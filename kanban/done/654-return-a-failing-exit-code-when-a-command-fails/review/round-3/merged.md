# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: c58849135166fb48bd717c6025d5ba37ff389944..12aa02cda606a189d6c8cba52a86fbdc6c3f7b0b
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/capabilities/capability-search.cs:10

Opportunity. CapabilitySearch.SearchAsync had no automated test, so the regression the card warns about (every search failure reported as "not installed") was guarded only by a manual smoke run. Fixed in fix pass 2: search-05 has Should_distinguish_failed_capability_search_from_missing_tool, which checks a missing tool and a failing stub in a child process. Fix pass 3 only moved that file's mediator namespace setting to the directory props and left the test unchanged.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/check-updates/check-updates-types.cs:7

Opportunity. Three Design regions still described the deleted CheckUpdatesEmitter and gave a false reason for public types. Fixed in fix pass 2: the regions describe the single call to UpdateChecker.CheckForUpdatesAsync, and the release DTO and its parser are internal. No source file changed since round 2.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:11

Opportunity. The [Unreleased] section had no entry for this change. Fixed in fix pass 2: entries cover NURU_I002 and the new stderr and exit code behaviour of the search commands. Unchanged since round 2.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: skills/tw-nuru/SKILL.md:489

Opportunity. The skill's TestTerminal example and bench-nuru discarded a top-level RunAsync result, and the skill did not mention NURU_I002. Fixed in fix pass 2: the example asserts the exit code, bench-nuru returns the result, and the skill explains NURU_I002. Unchanged since round 2.

## Reviewer summary

Round 3 found no new problems, and M1 to M4 are still fixed. I reviewed only the change since round 2: commit 6d5605310, which fixes the red CI run, plus kitchen commits.

Why CI was red: in run 52033170654 the only failing test was generator-46's check for `TimeWarp.Mediator.Generated.Mediator`. search-05 set a different mediator namespace with a `#:property` line. The combined CI test build also applies those lines from the files it includes, so the mediator was renamed for every test.

The fix: the namespace setting moved to `tests/timewarp-nuru-search-tests/Directory.Build.props`. Standalone search tests import that file and the combined CI build does not. With no override, the mediator generator package falls back to its default namespace, which is the one generator-46 expects. The generator-46 assertion is unchanged; only a lambda parameter in another test in that file was renamed, for TWA0023.

I ran no build, test, audit or hook. I read the CI log, the props files and the generator package's props. The recorded Fix pass 3 results show the build passing, search-05 passing 4 tests, generator-46 passing 7 tests after one rename, and the audit with zero failures.

Remaining risk: the combined `test-multi` job has not run on this fix. The latest CI run is still the red one on c73e2438b, and the PR showed no checks when I looked. CI must be green on the new head before merge.

The implementer's restatement matches the task, so I recorded no misread. I updated the review disposition in work.md and left it unstaged.

Follow-ups from earlier rounds, none blocking:
- The new wrapper test skips Windows.
- A few older documents outside the card's list still discard the `RunAsync` result.
- `--check-updates` still returns 0 when the check itself fails.
- `index clear --cli` returns 0 when nothing matches.
