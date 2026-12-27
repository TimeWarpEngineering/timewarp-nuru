# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 787661e20c8cb95ef1f6a7cb1a646a7d1db92276..5b9959dddcd92fbd8a3ac29b872484218f78e1eb
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/validation/repl-default-route-validator.cs:73

Violation. NURU_R006 misses a hidden route when the route has a bound boolean flag. AcceptsNoArguments treats every option with IsOptional false as required. The matcher does not: route-matcher-emitter.option-parsing.cs:50 requires a flag only when it is not optional AND not OptionDefinition.IsFlagBound(routeDefinition). A fluent `--force` without `?` has IsOptional false but stays optional once the handler binds it. Trigger: with AddRepl(), `.Map("clear --force").WithHandler((bool force) => ...)`, which is the normal fluent flag form. Bare `clear` reaches this route from the shell, but in the REPL the built-in clears the screen, and nothing warns. Checked with one targeted command, `dotnet build` of a throwaway /tmp project against the already built analyzer DLL, to test this one suspected bug: `history` reported NURU_R006, `clear --force` did not, and the generated matcher for `clear --force` has no __optionMissing guard. Impact: the silent hiding this task was meant to report remains for this route shape. Fix: in AcceptsNoArguments, count an option as required only when `!IsOptional && !(IsFlag && IsFlagBound(routeDefinition))`, matching the matcher, and correct the Design line about required options. Recurrence: extend Should_warn_only_for_spellings_intercepted_by_the_repl with `clear --force` bound to a bool (warns) and an unbound discriminator flag such as `cls --all` with a parameterless handler (does not warn).

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:14

Opportunity. The Unreleased section does not mention NURU_R006. Other new analyzer warnings (NURU_H010, NURU_I002, NURU_T001) each have an entry under Added, and the H010 and I002 entries say that builds treating warnings as errors will fail. Trigger: an app with AddRepl() and a route or alias such as `history` or `q` upgrades with warnings as errors. Impact: its build fails with no release note explaining why or what to do. Fix: add one Analyzer entry under Added saying that NURU_R006 warns when a built-in REPL command hides a route or alias, that builds treating warnings as errors will fail, and that the fix is to rename the route or alias (707). Recurrence: none proposed; this is release-note judgment.

### M3 — Severity: suggestion — Status: open

- Location: documentation/user/guides/using-repl-mode.md:89

Opportunity, documentation drift. This change settles that `help` is not a built-in REPL command and removes it from the generated list, but the user guide still says it is. Line 89 lists `help`, `?` under Special REPL Commands, and the Enhanced Help section (from about line 136) shows a `help` transcript with a `help, ?` row. HandleReplBuiltIn in source/timewarp-nuru/repl/repl-session.cs handles neither word, so both go to the app's own routes. The drift predates this change, but the change makes the guide and the generated help disagree. Trigger: a user follows the guide and types `help` in the REPL of an app with no `help` route. Impact: the documented command list does not appear. Fix: remove the `help`, `?` bullet and the false transcript, and point readers to `--help`. The same guide is a good place for one sentence saying that built-ins win over app routes and that NURU_R006 reports the collision. Check the two later uses of `help` in that file as well (a `myapp> help` example and a WelcomeMessage). Recurrence: none proposed; documentation edit only.

## Reviewer notes

Reviewed the full diff from 787661e20 to 5b9959ddd against the card, the goal restatement, the review disposition for RR-repl-09, and the code the change reaches: ReplSession.HandleReplBuiltIn, RouteForm and RouteDefinition.WordForms, RouteLocationLookup, the route matcher's option and flag rules, HelpEmitter, the REPL samples, and the existing help and key-binding tests.

What holds: the validator's names match the session's exactly. `key-bindings` is reported with any trailing words, and the other names only when the route can match that single word. Aliases and group prefixes go through WordForms, so an alias `q` is reported while `admin cls` and `clear cache` are not. NURU_R004 still depends on AutoStartWhenEmpty, and NURU_R006 depends only on AddRepl. The new diagnostic is a warning, is registered in AnalyzerReleases.Unshipped.md, and points to the route declaration. I found no other route in the repo that collides in an app that enables the REPL: `index clear` is grouped, and tools/nuru-key-bindings does not call AddRepl. The sample rename avoids the collision, and the existing help tests do not assert the removed `help` row.

What does not hold: AcceptsNoArguments disagrees with the matcher about bound boolean flags, so a common fluent route shape is hidden without a warning (M1). The changelog entry is missing (M2), and the REPL guide still documents `help` as a built-in (M3).

Not raised as a finding: the built-in names now appear in the session, the help emitter and the validator. The original reviewer suggested one shared list, but the final disposition and this card left that out.

The recorded Results and How to validate cover the build, the affected test file and the audit. No test covers a flag on a built-in name, which is the M1 gap. Conclusion: a fix pass is needed.
