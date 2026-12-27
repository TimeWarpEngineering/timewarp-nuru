# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 787661e20c8cb95ef1f6a7cb1a646a7d1db92276..5b9959dddcd92fbd8a3ac29b872484218f78e1eb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/repl-default-route-validator.cs:73

Violation. NURU_R006 misses a hidden route when the route has a bound boolean flag. AcceptsNoArguments treats every option with IsOptional false as required. The matcher does not: route-matcher-emitter.option-parsing.cs:50 requires a flag only when it is not optional AND not OptionDefinition.IsFlagBound(routeDefinition). A fluent `--force` without `?` has IsOptional false but stays optional once the handler binds it. Trigger: with AddRepl(), `.Map("clear --force").WithHandler((bool force) => ...)`, which is the normal fluent flag form. Bare `clear` reaches this route from the shell, but in the REPL the built-in clears the screen, and nothing warns. Checked with one targeted command, `dotnet build` of a throwaway /tmp project against the already built analyzer DLL, to test this one suspected bug: `history` reported NURU_R006, `clear --force` did not, and the generated matcher for `clear --force` has no __optionMissing guard. Impact: the silent hiding this task was meant to report remains for this route shape. Fix: in AcceptsNoArguments, count an option as required only when `!IsOptional && !(IsFlag && IsFlagBound(routeDefinition))`, matching the matcher, and correct the Design line about required options. Recurrence: extend Should_warn_only_for_spellings_intercepted_by_the_repl with `clear --force` bound to a bool (warns) and an unbound discriminator flag such as `cls --all` with a parameterless handler (does not warn).

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:14

Opportunity. The Unreleased section does not mention NURU_R006. Other new analyzer warnings (NURU_H010, NURU_I002, NURU_T001) each have an entry under Added, and the H010 and I002 entries say that builds treating warnings as errors will fail. Trigger: an app with AddRepl() and a route or alias such as `history` or `q` upgrades with warnings as errors. Impact: its build fails with no release note explaining why or what to do. Fix: add one Analyzer entry under Added saying that NURU_R006 warns when a built-in REPL command hides a route or alias, that builds treating warnings as errors will fail, and that the fix is to rename the route or alias (707). Recurrence: none proposed; this is release-note judgment.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/guides/using-repl-mode.md:89

Opportunity, documentation drift. This change settles that `help` is not a built-in REPL command and removes it from the generated list, but the user guide still says it is. Line 89 lists `help`, `?` under Special REPL Commands, and the Enhanced Help section (from about line 136) shows a `help` transcript with a `help, ?` row. HandleReplBuiltIn in source/timewarp-nuru/repl/repl-session.cs handles neither word, so both go to the app's own routes. The drift predates this change, but the change makes the guide and the generated help disagree. Trigger: a user follows the guide and types `help` in the REPL of an app with no `help` route. Impact: the documented command list does not appear. Fix: remove the `help`, `?` bullet and the false transcript, and point readers to `--help`. The same guide is a good place for one sentence saying that built-ins win over app routes and that NURU_R006 reports the collision. Check the two later uses of `help` in that file as well (a `myapp> help` example and a WelcomeMessage). Recurrence: none proposed; documentation edit only.

## Reviewer summary

Round 1 review of task 707 at 5b9959ddd. The change adds warning NURU_R006 to the existing REPL validator, renames the custom-keys sample route from `history` to `recent`, and removes `help` from the REPL command list in generated CLI help. All three card items are done, and built-in precedence is unchanged. The implementer's goal restatement matches the task, so I recorded no misread.

Three findings are open.
- M1 (bug): the validator treats a bound boolean flag as required, but the route matcher does not. `clear --force` with a `bool force` handler is hidden in the REPL for bare `clear`, and no warning appears.
- M2 (suggestion): the changelog does not mention the new warning, although other new analyzer warnings are listed there. It can fail builds that treat warnings as errors.
- M3 (suggestion): the REPL user guide still lists `help` and `?` as built-in REPL commands. The session handles neither.

Checks: I ran one targeted check for M1, a throwaway project in /tmp that referenced the analyzer DLL already built in this worktree. `history` produced NURU_R006 and `clear --force` did not. The generated matcher for `clear --force` has no missing-option guard, so it accepts bare `clear`. The probe did not compile to a runnable app because my project lacked some package references, so this evidence comes from the diagnostics and the generated source, not from running the app. I deleted the probe afterwards.

I did not run a build, test suite or audit. I relied on the recorded results: build passed, all 12 tests in the generator-49 file passed, and the audit had zero failures. The branch is 14 commits behind origin/master. Master's session code handles the same built-in names, and master has no changes in the analyzer project since the branch point, so I expect no conflict there. I left work.md unchanged because the disposition is not final.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
