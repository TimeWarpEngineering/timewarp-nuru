# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 4e9be48123886c933c7898a64370d6af837d65c0..b01eb6c9798d10eb23127dd5a549cce96049e07d
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/validation/repl-default-route-validator.cs:75

Violation, resolved in round 2. NURU_R006 missed a hidden route when the route had a bound boolean flag, such as `clear --force` with a `bool force` handler. AcceptsNoArguments now treats a handler-bound flag as optional, which matches the route matcher, and the generator test covers both the bound and the unbound case. This round's delta does not touch that code.

### M2 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity, resolved in round 2. The Unreleased section did not mention NURU_R006. It now has an Analyzer entry that says what the warning means, that builds treating warnings as errors will fail, and that the fix is to rename the route or alias.

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/user/guides/using-repl-mode.md:139

Opportunity, documentation drift, resolved in round 2. The REPL guide listed `help` and `?` as built-in commands. It now points to `--help` and says the app can define its own routes for `help` and `?`.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/options/repl-options.cs:34

Opportunity, resolved. The default REPL banner told users to type `help`, which is not a built-in command, so an app without a `help` route answered with an unknown command error. The default now says `--help`. The same hint is corrected at documentation/user/reference/nuru-app-options.md:40 and :233 and at samples/aspire-otel/nuru-client.cs:43, and the Design region in source/timewarp-nuru/help/help-options.cs no longer mentions a REPL help command. Recurrence: repl-01 Should_show_help_command and repl-09 Should_handle_help_command now send `--help` and assert that the registered command is listed. The changed banner assertion has its reason recorded in work.md.

## Reviewer notes

Reviewed the change since round 2 (4e9be4812 to b01eb6c97): six product files in commit bd857d04b, plus the work.md updates.

M4: read the new banner, the reference page, the Aspire sample and the HelpOptions design notes. In the session code, `--help` is not intercepted as a built-in, so it goes to the generated dispatcher, which handles it. Searched source, documentation, samples and tests for leftover hints that call `help` a REPL command. The only one left is in the REPL options sample, which defines its own `help` route.

Tests: the changed banner assertion is a deliberate text change with its reason recorded, not a weakened check. The two help tests are stronger than before, because they now require the registered command to appear in the output instead of only a clean exit. repl-13 and repl-14 still queue a bare `help` line; I left those alone because they do not claim it is a built-in.

Record: Results and How to validate cover this pass with a build, both changed test files and an audit with zero failures. The commits on origin/master that this branch lacks touch only kanban files. The goal restatement matches the task, so there is no misread.

Conclusion: M1 to M4 are fixed, there are no new findings, and the disposition is clean.
