# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c58849135166fb48bd717c6025d5ba37ff389944..4e091d2c029eac5fa3490e24c1303e66de90bfc8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru/capabilities/capability-search.cs:10

Opportunity. CapabilitySearch.SearchAsync has no automated test. Trigger (produced): any later edit to the exit-code or stderr forwarding, or to the Win32Exception filter. A search of tests/ finds no test that runs `--capabilities --search` or names CapabilitySearch; the only hit is a token in the routing-41 fuzz list. The new search-05 test runs the search tool directly and never goes through this wrapper. Impact: the regression the card warns about (every search failure reported as "not installed") and its Done-when (a failed search returns 1 with its own message) are guarded only by the manual smoke run in Results. Fix: add a test that runs an app with `--capabilities --search deploy` in a child process with a controlled PATH. Case 1: a stub `nuru` that writes a message to stderr and exits 1; expect exit 1, that message on stderr, and no install advice. Case 2: no `nuru` on PATH; expect exit 1 and the install advice. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru/check-updates/check-updates-types.cs:8

Opportunity. Design regions still describe the emitter this change deleted. Trigger (produced): reading these files after the move. check-updates-types.cs:8-12 says generated code in the consumer's assembly calls the public CheckUpdatesGitHubRelease.ParseReleases. nuru-app-builder-extensions.updates.cs:6-9 says CheckUpdatesEmitter emits the handler into the consumer's assembly. interceptor-emitter.scaffold.cs:25 says CheckUpdates is emitted once and shared across apps. Impact: Design regions are intent evidence, and these now give a false reason for keeping CheckUpdatesGitHubRelease and ParseReleases public; UpdateChecker in the same assembly is their only product caller. Fix: rewrite the three regions to say the generator emits one call to UpdateChecker.CheckForUpdatesAsync, and make CheckUpdatesGitHubRelease internal, since generator-65 already has an InternalsVisibleTo grant. Recurrence: generator-75 already pins the emitted call to the public UpdateChecker.

### M3 — Severity: suggestion — Status: open

- Location: changelog.md:8

Opportunity. The [Unreleased] section has no entry for this change. Trigger (produced): the next release. Three effects are visible to users: the new NURU_I002 warning, which fails the build of a consumer that treats warnings as errors and discards a top-level RunAsync result; `nuru search` and `nuru index rebuild` now exit 1 and write errors to stderr; and `--capabilities --search` now forwards the tool's own error and exit code. The sibling rules NURU_I001, NURU_A003 and NURU_T001 each have an entry there. Impact: a consumer whose build or script starts failing after the upgrade finds no explanation. Fix: add an Analyzer entry for NURU_I002 and an entry for the search exit codes, each tagged (654). Recurrence: none proposed beyond review.

### M4 — Severity: nit — Status: open

- Location: skills/tw-nuru/SKILL.md:489

Opportunity. Two in-repo places still discard a top-level RunAsync result and so trigger the new NURU_I002. Trigger (produced): the skill's TestTerminal example runs `await app.RunAsync(["demo"]);` as a top-level statement, and benchmarks/aot-benchmarks/bench-nuru/Program.cs:10 ends with `await app.RunAsync(args);` while referencing the analyzer project. Impact: an agent that copies the skill example into a runfile gets the warning, or a build error where warnings are errors; the benchmark builds with a warning because its props turn warnings-as-errors off, and it exits 0 on failure. The skill also explains NURU_I001 at line 63 but never mentions NURU_I002. Fix: write `(await app.RunAsync(["demo"])).ShouldBe(0);` in the skill, as the 06-testing samples now do; use `return await app.RunAsync(args);` in bench-nuru; and add one clause on NURU_I002 beside NURU_I001. Recurrence: NURU_I002 itself covers the compiled code.

## Reviewer notes

I reviewed the whole diff from ae76963f3 to 4e091d2c0 against the card, the implementer restatement and the recorded Results. The restatement matches the task.

RR-hosts-02: program.cs returns the RunAsync result. Every error branch in search-query.cs and index-rebuild-command.cs that the card names now writes to stderr and sets NuruCallContext.CurrentExitCode to 1. That value falls back to Environment.ExitCode or to the shared call context object, so setting it inside a nested async method reaches the caller. A failed auto-index stops before the search, and a zero-hit search still returns 0. In rebuild --all, a missing indexed executable now counts as a failure and the loop continues.

RR-emit-12: I compared the old emitted update-check text with UpdateChecker line by line. The behaviour is the same, and the removed branches were redundant. CapabilitySearch passes the same arguments as before, forwards stderr, stdout and the exit code, and limits install advice to native error 2. The Design regions left behind are stale (M2), and the wrapper has no automated test (M1).

RR-x-01 and NURU_I002: all eleven named places return the result, and the testing samples assert exit codes instead of discarding them. That strengthens the samples and does not silence the rule. The rule's syntax walk handles await, parentheses, ConfigureAwait, conditional access and a true discard assignment, and it excludes local functions and lambdas. The generator-72 test pins three positive and three negative cases. Two other in-repo places still trigger the rule (M4), and the changelog has no entry (M3).

I ran no gates and no targeted command. The recorded results cover the changed test files, the build, the sample builds and the audit. Conclusion: the behaviour is correct, with four small open findings for a fix pass.
