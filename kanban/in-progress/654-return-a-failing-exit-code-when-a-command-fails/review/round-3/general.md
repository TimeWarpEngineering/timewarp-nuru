# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: c58849135166fb48bd717c6025d5ba37ff389944..12aa02cda606a189d6c8cba52a86fbdc6c3f7b0b
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/capabilities/capability-search.cs:10

Opportunity. CapabilitySearch.SearchAsync had no automated test, so the regression the card warns about (every search failure reported as "not installed") was guarded only by a manual smoke run. Fixed in fix pass 2: search-05 has Should_distinguish_failed_capability_search_from_missing_tool, which checks a missing tool and a failing stub in a child process. Fix pass 3 only moved that file's mediator namespace setting to the directory props and left the test unchanged.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/check-updates/check-updates-types.cs:7

Opportunity. Three Design regions still described the deleted CheckUpdatesEmitter and gave a false reason for public types. Fixed in fix pass 2: the regions describe the single call to UpdateChecker.CheckForUpdatesAsync, and the release DTO and its parser are internal. No source file changed since round 2.

### M3 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity. The [Unreleased] section had no entry for this change. Fixed in fix pass 2: entries cover NURU_I002 and the new stderr and exit code behaviour of the search commands. Unchanged since round 2.

### M4 — Severity: nit — Status: fixed

- Location: skills/tw-nuru/SKILL.md:489

Opportunity. The skill's TestTerminal example and bench-nuru discarded a top-level RunAsync result, and the skill did not mention NURU_I002. Fixed in fix pass 2: the example asserts the exit code, bench-nuru returns the result, and the skill explains NURU_I002. Unchanged since round 2.

## Reviewer notes

I reviewed the delta from c73e2438b to 12aa02cda: one props file, two test files and work.md. No source, sample or skill file changed.

Cause: the log of CI run 52033170654 shows one failed assertion, generator-46's check for TimeWarp.Mediator.Generated.Mediator. tests/ci-tests/Directory.Build.props turns on ExperimentalFileBasedProgramEnableTransitiveDirectives, so the #:property line in search-05 applied to the whole combined assembly.

Fix: the override now sits in the search tests' Directory.Build.props, which the CI runner does not import. The mediator generator package sets its default namespace only when the property is empty, so the search override holds in standalone runs and the combined build gets the default. No search test names the generated namespace, so applying the setting to the whole folder breaks none of them. No test file sets TimeWarpMediatorNamespace by directive any more. The combined build already suppresses CS0436, so the default name does not cause a new compile error there.

No check was weakened: generator-46's assertion is unchanged, and its only edit renames a lambda parameter for TWA0023.

The Fix pass 3 record covers the change and says plainly that the combined job was not run. I ran no gates and no targeted command. Conclusion: no new findings, M1 to M4 remain fixed, and the disposition is clean. A green test-multi run on the new head is still needed as the final proof.
