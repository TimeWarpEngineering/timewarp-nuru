# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5b9959dddcd92fbd8a3ac29b872484218f78e1eb..4e9be48123886c933c7898a64370d6af837d65c0
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/validation/repl-default-route-validator.cs:75

Violation, resolved. NURU_R006 missed a hidden route when the route had a bound boolean flag, such as `clear --force` with a `bool force` handler. AcceptsNoArguments now counts an option as required only when it is not optional and is not a handler-bound flag. That matches the matcher at route-matcher-emitter.option-parsing.cs:50 for flags and :87 for value options. The Design region states the rule. Should_warn_only_for_spellings_intercepted_by_the_repl now expects a warning for `clear --force` and none for the unbound `cls --all`. NURU_R004 shares the helper and gets the same correction for a top-level default route with a bound flag.

### M2 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity, resolved. The Unreleased section did not mention NURU_R006. It now has an Analyzer entry under Added that says what the warning means, that builds treating warnings as errors will fail, and that the fix is to rename the route or alias (707).

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/user/guides/using-repl-mode.md:88

Opportunity, documentation drift, resolved. The REPL guide listed `help` and `?` as built-in commands. The bullet, the false transcript and the completion section that showed a `help` command are gone. The guide points to `--help`, states that built-ins take precedence, and names NURU_R006. The calculator example's WelcomeMessage in the same file now says `--help`. The text survived the merge with origin/master.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru/options/repl-options.cs:34

Opportunity. The default REPL banner still tells users to type `help`, which this task settled is not a built-in command. ReplOptions.WelcomeMessage defaults to "TimeWarp.Nuru REPL Mode. Type 'help' for commands, 'exit' to quit." HandleReplBuiltIn in repl-session.cs does not handle `help`, and the generated dispatcher answers only `--help` and `-h`. Trigger (produced): any app that calls AddRepl() with the default banner and has no `help` route; the user types `help` as told. Impact: they get "Unknown command. Use --help for usage." instead of the command list. The banner predates this change and round 1 missed it, but the generated help and the guide now contradict it. Found by reading the code; no command was run. Fix: change the default to "Type '--help' for commands, 'exit' to quit." and update the assertion that pins the old text at tests/timewarp-nuru-tests/repl/repl-01-session-lifecycle.cs:39, recording why the expected text changed. Correct the same hint at documentation/user/reference/nuru-app-options.md:40 and :233 and at samples/aspire-otel/nuru-client.cs:43, whose app has no `help` route. In the Design region at source/timewarp-nuru/help/help-options.cs:11-13, remove `literal help` from the REPL command list and the claim that a REPL help command still shows them. Leave samples/endpoints/10-repl/options/options.cs alone, because that sample defines its own `help` route. Recurrence: extend the repl-01 welcome test, or repl-09 Should_handle_help_command, to send the command the banner names and assert that the command list appears; today those `help` tests only check for "Goodbye!", so they pass although `help` fails.

## Reviewer notes

Reviewed the change since round 1 (5b9959ddd to 4e9be4812): the fix commit f5b782e24, the merge e1aaa4b44 with its conflict resolutions, and the task's remaining diff against the merged master commit c837e6a84. Checked them against the card, the goal restatement and the RR-repl-09 disposition in task 643.

M1: compared AcceptsNoArguments with the matcher's rules for flags, value options and positional parameters, and with OptionDefinition.IsFlagBound. They agree for flags and single-value options. The extended test covers a bound flag and an unbound discriminator flag. The session's built-in names still match the validator's names after master's changes to repl-session.cs.

M2 and M3: the changelog entry and the guide edits are accurate and complete within those files. The merge kept master's active-profile wording and did not bring back the false `help` transcript.

New: searched for other places that call `help` a REPL built-in. The default welcome banner, one reference page, one sample and one Design region still do, which is M4. The card asks to remove `help` from the built-in list or handle it, and the banner is the most visible place that makes the same claim, so I judged it in scope.

Record: Results and How to validate cover the build, the affected generator tests, two REPL test files after the merge, and the audit on all three passes. That covers the delta. Commits on origin/master since the merge touch only kanban files. The goal restatement matches the task, so there is no misread. Conclusion: one small fix pass for M4.
