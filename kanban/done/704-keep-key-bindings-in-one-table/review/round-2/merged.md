# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c19cde6202ccffe0a9965292bd3e4d2717c66f1e..db706eaf98448a00d3225be137d06f4af9a0db79
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/repl-session.cs:215

Violation. With piped stdin or EnableArrowHistory=false, an invalid keybindings.json made any `key-bindings` command throw out of the REPL, because the reader was built before the arguments were parsed and nothing caught KeyBindingConfigException. Fixed in 31001bf11: ShowKeyBindings takes a Func<ReplConsoleReader>, calls it only when no profile was given, and writes a KeyBindingConfigException message to the error stream. A failed build leaves the reader field null, so a later command can try again. The new repl-49 test Should_keep_processing_piped_commands_after_invalid_key_binding_config covers the config error, the usage error, the Default listing, the goodbye message and exit code 0.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/key-bindings/key-binding-catalog.assignments.cs:61

Opportunity. Nothing enforced that every registered action has a description, although the active listing depends on it. Fixed in 31001bf11: EnsureTable loops over KeyBindingActionRegistry.GetAvailableActions() and throws when a description is missing, and RenderActive calls EnsureTable first. Catalog assignments are still covered, because each must name a registered action.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity. The breaking ReplOptions and KeyBindingConfigLoader.ResolveStartupProfile changes had no changelog entry. Fixed: a BREAKING entry under Unreleased, Changed (704) shows the enum replacement, the IKeyBindingProfile? type, the new ResolveStartupProfile parameters and the new listing behavior. The entry survived the merge of origin/master next to the 703 entry.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/repl/key-bindings/key-binding-catalog.assignments.cs:80

Opportunity. The KillLineToRing description did not say what the key deletes. Fixed: it now reads "Delete from the cursor to the end of the line and save it in the kill ring.", which matches the handler.

## Reviewer summary

Round 2 review of task 704 at db706eaf9. All four round 1 findings are fixed, and I found no new ones, so the disposition is clean.

- M1: `key-bindings` now builds the reader only when it lists the active profile, and it reports a bad config file on the error stream. A piped session keeps running. A new test in repl-49 covers the bad config, a usage error, the explicit Default listing and a normal exit.
- M2: the catalog check now requires a description for every registered action, and the active listing runs that check.
- M3: the changelog has a BREAKING entry for 704 with migration steps.
- M4: the KillLineToRing description now says what it deletes and saves.

I also checked the merge of origin/master (3e44b72ba). Outside the kanban folder, the branch differs from origin/master only in task 704 files, and both breaking-change notices are in the changelog.

I ran no build, tests or audit; this review is from reading the code and the recorded results. The implementer recorded a passing build, six passing REPL test files including repl-49, and an audit with 0 failures and 2 warnings. After the master merge only the build and audit were recorded again, so CI is the first test run on the merged code.

I added the review disposition to `## Results` in work.md and left it unstaged for the host.
