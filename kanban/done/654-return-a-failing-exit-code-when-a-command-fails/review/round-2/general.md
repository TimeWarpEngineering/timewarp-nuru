# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4e091d2c029eac5fa3490e24c1303e66de90bfc8..b4c3b7c62d070f275658ddb3906b41737de8c14a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/capabilities/capability-search.cs:10

Opportunity. CapabilitySearch.SearchAsync had no automated test, so the regression the card warns about (every search failure reported as "not installed") was guarded only by a manual smoke run. Fixed: search-05 now has Should_distinguish_failed_capability_search_from_missing_tool. It runs `--capabilities --search deploy` in a child process with a controlled PATH. A missing tool must give exit 1 with the install advice. A stub that fails must give exit 1 with stderr equal to exactly its own message, which also rules out install advice. The test returns early on Windows.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/check-updates/check-updates-types.cs:7

Opportunity. Three Design regions still described the deleted CheckUpdatesEmitter and gave a false reason for public types. Fixed: check-updates-types.cs, nuru-app-builder-extensions.updates.cs and interceptor-emitter.scaffold.cs now say the generator emits one call to UpdateChecker.CheckForUpdatesAsync. CheckUpdatesGitHubRelease and ParseReleases are internal. Their only callers are UpdateChecker and generator-65, which has an InternalsVisibleTo grant.

### M3 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity. The [Unreleased] section had no entry for this change. Fixed: an Added entry covers NURU_I002, including the effect on builds that treat warnings as errors and the code to use instead. A Fixed entry covers the stderr and exit code changes in `nuru search`, `nuru index rebuild` and `--capabilities --search`. Both are tagged (654).

### M4 — Severity: nit — Status: fixed

- Location: skills/tw-nuru/SKILL.md:489

Opportunity. The skill's TestTerminal example and bench-nuru still discarded a top-level RunAsync result, and the skill did not mention NURU_I002. Fixed: the example now reads `(await app.RunAsync(["demo"])).ShouldBe(0);`, bench-nuru returns the result, and line 63 explains NURU_I002 beside NURU_I001. A search of the .cs files for a plain `await <name>.RunAsync(...)` statement at the start of a line found no other discarded NuruApp result.

## Reviewer notes

I reviewed the fix delta from 4e091d2c0 to b4c3b7c62 against findings M1 to M4, the card, and the Fix pass 2 record in work.md.

M1: the new search-05 test exercises CapabilitySearch through a real child process. PATH points at an empty temporary folder first, then at the same folder holding a failing `nuru` stub. The exact stderr match in the stub case would fail if the wrapper added install advice or lost the tool's message. The CI assembly includes the search test folder.

M2: the rewritten Design regions match the code. Making the DTO internal leaves no broken caller in the repository, because only UpdateChecker and generator-65 use it, and generator-65 has access.

M3 and M4: the changelog entries match the behaviour in the code, and the skill example and benchmark no longer discard the exit code.

The only other product-tree change renames a lambda parameter in routing-41 to satisfy TWA0023. It leaves the assertion unchanged, so no check was weakened.

The recorded results cover the build, the four listed test files and the audit. I ran no gates and no targeted command. Conclusion: all four findings are fixed, there are no new findings, and the disposition is clean.
