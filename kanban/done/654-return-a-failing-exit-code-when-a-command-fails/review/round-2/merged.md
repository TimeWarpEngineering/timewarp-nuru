# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4e091d2c029eac5fa3490e24c1303e66de90bfc8..b4c3b7c62d070f275658ddb3906b41737de8c14a
- Round: 2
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

Opportunity. CapabilitySearch.SearchAsync had no automated test, so the regression the card warns about (every search failure reported as "not installed") was guarded only by a manual smoke run. Fixed: search-05 now has Should_distinguish_failed_capability_search_from_missing_tool. It runs `--capabilities --search deploy` in a child process with a controlled PATH. A missing tool must give exit 1 with the install advice. A stub that fails must give exit 1 with stderr equal to exactly its own message, which also rules out install advice. The test returns early on Windows.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/check-updates/check-updates-types.cs:7

Opportunity. Three Design regions still described the deleted CheckUpdatesEmitter and gave a false reason for public types. Fixed: check-updates-types.cs, nuru-app-builder-extensions.updates.cs and interceptor-emitter.scaffold.cs now say the generator emits one call to UpdateChecker.CheckForUpdatesAsync. CheckUpdatesGitHubRelease and ParseReleases are internal. Their only callers are UpdateChecker and generator-65, which has an InternalsVisibleTo grant.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:11

Opportunity. The [Unreleased] section had no entry for this change. Fixed: an Added entry covers NURU_I002, including the effect on builds that treat warnings as errors and the code to use instead. A Fixed entry covers the stderr and exit code changes in `nuru search`, `nuru index rebuild` and `--capabilities --search`. Both are tagged (654).

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: skills/tw-nuru/SKILL.md:489

Opportunity. The skill's TestTerminal example and bench-nuru still discarded a top-level RunAsync result, and the skill did not mention NURU_I002. Fixed: the example now reads `(await app.RunAsync(["demo"])).ShouldBe(0);`, bench-nuru returns the result, and line 63 explains NURU_I002 beside NURU_I001. A search of the .cs files for a plain `await <name>.RunAsync(...)` statement at the start of a line found no other discarded NuruApp result.

## Reviewer summary

Round 2 reviewed the fix pass from 4e091d2c0 to b4c3b7c62. All four round 1 findings are fixed, I found no new ones, and the disposition is clean.

- M1: search-05 now runs an app with `--capabilities --search` in a child process with a controlled PATH. It checks that a missing tool gives exit 1 with install advice, and that a failing `nuru` stub gives exit 1 with only its own message.
- M2: the three Design regions now describe the single call to UpdateChecker, and the release DTO and its parser are internal.
- M3: the changelog has entries for NURU_I002 and for the new search exit codes.
- M4: the skill example asserts the exit code, the skill explains NURU_I002, and bench-nuru returns the result.

The implementer's restatement matches the task, so I recorded no misread. I ran no build, test, audit or hook, and no targeted command. I relied on the recorded Fix pass 2 results: the build passed, the four listed test files passed after two of them were rerun, and the audit had zero failures. I added the review disposition to Results in work.md and left it unstaged.

Limits and follow-ups, none blocking:
- The new wrapper test returns early on Windows, so that path is checked only on Unix.
- A few older documents outside the eleven places the card names still end with a discarded `await app.RunAsync(args);`: the 2025-07-28 launch blog, two blips and a presentation.
- From round 1: `--check-updates` still returns 0 when the check itself fails, and `index clear --cli` returns 0 when nothing matches.
