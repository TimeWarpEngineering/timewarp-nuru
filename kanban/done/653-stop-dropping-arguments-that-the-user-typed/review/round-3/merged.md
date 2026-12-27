# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 848ee2d66795623067870fe12fb0f4fd05d1480b..cf0af37909fb3a7ce32a86bd8de8859ad18649f0
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-13-ioptions-parameter-injection.cs:86

Violation, fixed in round 2. Two tests passed flat overrides (--MyKey=MyValue, --Environment=Production) that the change turned into unknown options. They now use --Test:MyKey and --Test:Environment. Results records 5 passed for this file. Not touched since round 2.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs:314

Violation, fixed in round 2. The raw-route test expected the flat --lines=40 to set configuration. It now uses --Tail:Lines=40, and a new test pins that a flat --lines=40 reaches only the handler. Results records 19 passed. Not touched since round 2.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/routing/routing-12-colon-filtering.cs:91

Violation, fixed in round 2. Three tests expected an app without configuration to drop --Section:Key=value. Those apps now call AddConfiguration(), and routing-37 and generator-52 pin the no-configuration case. Results records 11 passed. Not touched since round 2.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/configuration.md:85

Opportunity, documentation drift, fixed in round 2. The override rule is stated in configuration.md, the routing and migration docs link to it, and changelog.md has a breaking-change entry. The one place this finding missed was raised as M7, which is now fixed too.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-52-configuration-detection.cs:309

Opportunity, fixed in round 2. generator-52 covers a referenced endpoint handler that takes IOptions<T> and a referenced behavior that takes IConfiguration, as well as the referenced service. Results records 17 passed. Not touched since round 2.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/locators/add-configuration-locator.cs:6

Opportunity, fixed in round 2. The three Design regions describe the compilation-wide syntax search, the per-app constructor check and the hierarchical-only filter, which matches the code. Not touched since round 2.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/agent-invocation.md:155

Opportunity, documentation drift, fixed in 6fc0454ea. The page said the attached slash forms exit 1. It now says only --json-args= and --json-args: exit 1, and that /json-args={} and /json-args:{} are ordinary positional values. This matches json-args-emitter.cs:90-91 and the assertions in routing-33-json-args.cs:248-265. No other document outside kanban/ mentions the slash form.

## Reviewer summary

Round 3 is clean: M7 is fixed, there are no new findings, and nothing is open.

The only product change since round 2 is one line, documentation/user/features/agent-invocation.md:155. It now says that attaching a value with `--json-args=` or `--json-args:` exits 1, and that `/json-args={}` and `/json-args:{}` are ordinary positional values. That matches the generator, which rejects only the two double-dash forms, and routing-33, which checks all four spellings. No other document outside the kanban folder mentions the slash form.

I ran no build, tests or audit. The implementer's record for this fix covers the build, routing-33 (15 passed) and the audit (48 checks, no failures).

Follow-up for the merge: the recorded test runs cover the affected files one by one, not the full CI assembly, so CI is the first full run of the merged tree. The branch is also 12 commits behind the local master ref.

The implementer's restatement matches the task, so there is no misread. I added the round 3 result and the clean disposition to Results in work.md and left it unstaged for the host.
