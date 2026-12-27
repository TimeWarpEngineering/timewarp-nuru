# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 848ee2d66795623067870fe12fb0f4fd05d1480b..cf0af37909fb3a7ce32a86bd8de8859ad18649f0
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-13-ioptions-parameter-injection.cs:86

Violation, fixed in round 2. Two tests passed flat overrides (--MyKey=MyValue, --Environment=Production) that the change turned into unknown options. They now use --Test:MyKey and --Test:Environment. Results records 5 passed for this file. Not touched since round 2.

### M2 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs:314

Violation, fixed in round 2. The raw-route test expected the flat --lines=40 to set configuration. It now uses --Tail:Lines=40, and a new test pins that a flat --lines=40 reaches only the handler. Results records 19 passed. Not touched since round 2.

### M3 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/routing/routing-12-colon-filtering.cs:91

Violation, fixed in round 2. Three tests expected an app without configuration to drop --Section:Key=value. Those apps now call AddConfiguration(), and routing-37 and generator-52 pin the no-configuration case. Results records 11 passed. Not touched since round 2.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/configuration.md:85

Opportunity, documentation drift, fixed in round 2. The override rule is stated in configuration.md, the routing and migration docs link to it, and changelog.md has a breaking-change entry. The one place this finding missed was raised as M7, which is now fixed too.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-52-configuration-detection.cs:309

Opportunity, fixed in round 2. generator-52 covers a referenced endpoint handler that takes IOptions<T> and a referenced behavior that takes IConfiguration, as well as the referenced service. Results records 17 passed. Not touched since round 2.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/locators/add-configuration-locator.cs:6

Opportunity, fixed in round 2. The three Design regions describe the compilation-wide syntax search, the per-app constructor check and the hierarchical-only filter, which matches the code. Not touched since round 2.

### M7 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/agent-invocation.md:155

Opportunity, documentation drift, fixed in 6fc0454ea. The page said the attached slash forms exit 1. It now says only --json-args= and --json-args: exit 1, and that /json-args={} and /json-args:{} are ordinary positional values. This matches json-args-emitter.cs:90-91 and the assertions in routing-33-json-args.cs:248-265. No other document outside kanban/ mentions the slash form.

## Reviewer notes

Reviewed the changes from 848ee2d66 to cf0af3790. Outside the kanban folder, that is one changed line in documentation/user/features/agent-invocation.md, from commit 6fc0454ea. The rest is kitchen records.

I compared the new wording with the emitted check in json-args-emitter.cs, which rejects only --json-args= and --json-args:, and with routing-33, which expects those two to exit 1 and both slash forms to exit 0 and reach the handler unchanged. The text is accurate, so M7 is fixed. A repository search outside kanban/ and artifacts/ found no other document that mentions /json-args.

M1 to M6 were confirmed fixed in round 2, and none of their files has changed since. The Round 2 fix section in work.md records the build, routing-33 and audit results and says how to smoke all four spellings, which covers this change. The restatement matches the task. No new findings.
