# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c58849135166fb48bd717c6025d5ba37ff389944..4e091d2c029eac5fa3490e24c1303e66de90bfc8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/capabilities/capability-search.cs:10

Opportunity. CapabilitySearch.SearchAsync has no automated test. Trigger (produced): any later edit to the exit-code or stderr forwarding, or to the Win32Exception filter. A search of tests/ finds no test that runs `--capabilities --search` or names CapabilitySearch; the only hit is a token in the routing-41 fuzz list. The new search-05 test runs the search tool directly and never goes through this wrapper. Impact: the regression the card warns about (every search failure reported as "not installed") and its Done-when (a failed search returns 1 with its own message) are guarded only by the manual smoke run in Results. Fix: add a test that runs an app with `--capabilities --search deploy` in a child process with a controlled PATH. Case 1: a stub `nuru` that writes a message to stderr and exits 1; expect exit 1, that message on stderr, and no install advice. Case 2: no `nuru` on PATH; expect exit 1 and the install advice. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/check-updates/check-updates-types.cs:8

Opportunity. Design regions still describe the emitter this change deleted. Trigger (produced): reading these files after the move. check-updates-types.cs:8-12 says generated code in the consumer's assembly calls the public CheckUpdatesGitHubRelease.ParseReleases. nuru-app-builder-extensions.updates.cs:6-9 says CheckUpdatesEmitter emits the handler into the consumer's assembly. interceptor-emitter.scaffold.cs:25 says CheckUpdates is emitted once and shared across apps. Impact: Design regions are intent evidence, and these now give a false reason for keeping CheckUpdatesGitHubRelease and ParseReleases public; UpdateChecker in the same assembly is their only product caller. Fix: rewrite the three regions to say the generator emits one call to UpdateChecker.CheckForUpdatesAsync, and make CheckUpdatesGitHubRelease internal, since generator-65 already has an InternalsVisibleTo grant. Recurrence: generator-75 already pins the emitted call to the public UpdateChecker.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:8

Opportunity. The [Unreleased] section has no entry for this change. Trigger (produced): the next release. Three effects are visible to users: the new NURU_I002 warning, which fails the build of a consumer that treats warnings as errors and discards a top-level RunAsync result; `nuru search` and `nuru index rebuild` now exit 1 and write errors to stderr; and `--capabilities --search` now forwards the tool's own error and exit code. The sibling rules NURU_I001, NURU_A003 and NURU_T001 each have an entry there. Impact: a consumer whose build or script starts failing after the upgrade finds no explanation. Fix: add an Analyzer entry for NURU_I002 and an entry for the search exit codes, each tagged (654). Recurrence: none proposed beyond review.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: skills/tw-nuru/SKILL.md:489

Opportunity. Two in-repo places still discard a top-level RunAsync result and so trigger the new NURU_I002. Trigger (produced): the skill's TestTerminal example runs `await app.RunAsync(["demo"]);` as a top-level statement, and benchmarks/aot-benchmarks/bench-nuru/Program.cs:10 ends with `await app.RunAsync(args);` while referencing the analyzer project. Impact: an agent that copies the skill example into a runfile gets the warning, or a build error where warnings are errors; the benchmark builds with a warning because its props turn warnings-as-errors off, and it exits 0 on failure. The skill also explains NURU_I001 at line 63 but never mentions NURU_I002. Fix: write `(await app.RunAsync(["demo"])).ShouldBe(0);` in the skill, as the 06-testing samples now do; use `return await app.RunAsync(args);` in bench-nuru; and add one clause on NURU_I002 beside NURU_I001. Recurrence: NURU_I002 itself covers the compiled code.

## Reviewer summary

Round 1 review of commit 4e091d2c0 against base ae76963f3. The core change is correct and matches both the card and the implementer's restatement, so I recorded no misread.

What works, from reading the code:
- The search tool returns the `RunAsync` result. Its handlers write errors to stderr and set exit code 1, including a failed auto-index and a partial `--all` rebuild.
- The emitted search and update-check code is now ordinary methods in TimeWarp.Nuru, and the generator emits one call to each. The moved update-check logic matches the old emitted text.
- The `--capabilities --search` wrapper forwards the tool's own stderr and exit code. It gives install advice only when the executable is missing.
- NURU_I002 covers awaited, `ConfigureAwait`, `_ =` and conditional-access discards, and it skips local functions and lambdas.
- All eleven named places return the result.

Four findings are open, and none is a behaviour bug:
- M1: the moved search wrapper has no automated test.
- M2: Design regions still describe the deleted emitter.
- M3: the changelog has no entry.
- M4: two in-repo places still trigger the new warning.

I ran no build, test, audit or hook. I read the diff, the call sites and the recorded Results, which cover the three touched test files, the build, 68 sample builds and the audit.

Possible follow-up outside this card: `--check-updates` still returns 0 when the check itself fails, as it did before, and `index clear --cli` with no match also returns 0.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
