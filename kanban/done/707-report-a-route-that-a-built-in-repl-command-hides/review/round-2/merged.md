# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5b9959dddcd92fbd8a3ac29b872484218f78e1eb..4e9be48123886c933c7898a64370d6af837d65c0
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/repl-default-route-validator.cs:75

Violation, resolved. NURU_R006 missed a hidden route when the route had a bound boolean flag, such as `clear --force` with a `bool force` handler. AcceptsNoArguments now counts an option as required only when it is not optional and is not a handler-bound flag. That matches the matcher at route-matcher-emitter.option-parsing.cs:50 for flags and :87 for value options. The Design region states the rule. Should_warn_only_for_spellings_intercepted_by_the_repl now expects a warning for `clear --force` and none for the unbound `cls --all`. NURU_R004 shares the helper and gets the same correction for a top-level default route with a bound flag.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:11

Opportunity, resolved. The Unreleased section did not mention NURU_R006. It now has an Analyzer entry under Added that says what the warning means, that builds treating warnings as errors will fail, and that the fix is to rename the route or alias (707).

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/guides/using-repl-mode.md:88

Opportunity, documentation drift, resolved. The REPL guide listed `help` and `?` as built-in commands. The bullet, the false transcript and the completion section that showed a `help` command are gone. The guide points to `--help`, states that built-ins take precedence, and names NURU_R006. The calculator example's WelcomeMessage in the same file now says `--help`. The text survived the merge with origin/master.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/options/repl-options.cs:34

Opportunity. The default REPL banner still tells users to type `help`, which this task settled is not a built-in command. ReplOptions.WelcomeMessage defaults to "TimeWarp.Nuru REPL Mode. Type 'help' for commands, 'exit' to quit." HandleReplBuiltIn in repl-session.cs does not handle `help`, and the generated dispatcher answers only `--help` and `-h`. Trigger (produced): any app that calls AddRepl() with the default banner and has no `help` route; the user types `help` as told. Impact: they get "Unknown command. Use --help for usage." instead of the command list. The banner predates this change and round 1 missed it, but the generated help and the guide now contradict it. Found by reading the code; no command was run. Fix: change the default to "Type '--help' for commands, 'exit' to quit." and update the assertion that pins the old text at tests/timewarp-nuru-tests/repl/repl-01-session-lifecycle.cs:39, recording why the expected text changed. Correct the same hint at documentation/user/reference/nuru-app-options.md:40 and :233 and at samples/aspire-otel/nuru-client.cs:43, whose app has no `help` route. In the Design region at source/timewarp-nuru/help/help-options.cs:11-13, remove `literal help` from the REPL command list and the claim that a REPL help command still shows them. Leave samples/endpoints/10-repl/options/options.cs alone, because that sample defines its own `help` route. Recurrence: extend the repl-01 welcome test, or repl-09 Should_handle_help_command, to send the command the banner names and assert that the command list appears; today those `help` tests only check for "Goodbye!", so they pass although `help` fails.

## Reviewer summary

Round 2 review of task 707 at 4e9be4812. All three round 1 findings are fixed. I opened one new finding, M4, so the task needs one more small fix pass.

- M1 is fixed. The validator now treats a flag the handler binds as optional, which is the same rule the route matcher uses. The extended test expects a warning for `clear --force` with a bool handler and none for `cls --all` with a parameterless handler.
- M2 is fixed. The changelog has an entry for NURU_R006 that covers builds treating warnings as errors and tells the reader to rename the route or alias.
- M3 is fixed. The REPL guide no longer lists `help` or `?` as built-ins and points readers to `--help`. It also says that built-ins take precedence and that NURU_R006 reports the conflict.

M4 (suggestion, open): the REPL's default welcome banner still says "Type 'help' for commands". In an app with no `help` route, that prints "Unknown command. Use --help for usage." The same wrong hint appears in one reference page and one sample, and the Design region in help-options.cs says a REPL help command exists. The banner is older than this task and round 1 should have caught it. This task settled that `help` is not a built-in, so the banner now contradicts it.

The merge of origin/master resolved its guide conflict correctly and kept master's wording for the key-bindings row. The commits on origin/master since that merge touch only kanban files. The implementer's restatement matches the card, so I recorded no misread.

I ran no build, tests, audit or targeted command; this review is from reading the code and the record. The record says the build passed, the three named test files passed (12, 8 and 17 tests), and the audit had zero failures. I wrote no kitchen files, and work.md still needs the final review disposition once M4 is settled.

## Reviewer detail

fix pass needed for open findings M4
