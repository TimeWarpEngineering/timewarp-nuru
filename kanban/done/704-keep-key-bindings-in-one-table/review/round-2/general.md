# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c19cde6202ccffe0a9965292bd3e4d2717c66f1e..db706eaf98448a00d3225be137d06f4af9a0db79
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/repl/repl-session.cs:215

Violation. With piped stdin or EnableArrowHistory=false, an invalid keybindings.json made any `key-bindings` command throw out of the REPL, because the reader was built before the arguments were parsed and nothing caught KeyBindingConfigException. Fixed in 31001bf11: ShowKeyBindings takes a Func<ReplConsoleReader>, calls it only when no profile was given, and writes a KeyBindingConfigException message to the error stream. A failed build leaves the reader field null, so a later command can try again. The new repl-49 test Should_keep_processing_piped_commands_after_invalid_key_binding_config covers the config error, the usage error, the Default listing, the goodbye message and exit code 0.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru/repl/key-bindings/key-binding-catalog.assignments.cs:61

Opportunity. Nothing enforced that every registered action has a description, although the active listing depends on it. Fixed in 31001bf11: EnsureTable loops over KeyBindingActionRegistry.GetAvailableActions() and throws when a description is missing, and RenderActive calls EnsureTable first. Catalog assignments are still covered, because each must name a registered action.

### M3 — Severity: suggestion — Status: fixed

- Location: changelog.md:83

Opportunity. The breaking ReplOptions and KeyBindingConfigLoader.ResolveStartupProfile changes had no changelog entry. Fixed: a BREAKING entry under Unreleased, Changed (704) shows the enum replacement, the IKeyBindingProfile? type, the new ResolveStartupProfile parameters and the new listing behavior. The entry survived the merge of origin/master next to the 703 entry.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/repl/key-bindings/key-binding-catalog.assignments.cs:80

Opportunity. The KillLineToRing description did not say what the key deletes. Fixed: it now reads "Delete from the cursor to the end of the line and save it in the kill ring.", which matches the handler.

## Reviewer notes

Reviewed the delta since c19cde620: fix commit 31001bf11, the changelog entry, and merge 0bd471939 of origin/master at 3e44b72ba.

The fixes for M1 to M4 match what round 1 asked for. I traced the failure paths of the deferred reader. A malformed, unreadable or directory config path raises KeyBindingConfigException, and an empty file or an undefined enum value raises ArgumentException. ShowKeyBindings catches both and the session continues. Argument errors and explicit profile listings no longer touch the config file. The new test restores the environment variable and deletes its temp file.

The merge is clean. Apart from kanban files, the branch differs from origin/master only in task 704 files, so no upstream work from task 703 was reverted. The one origin/master commit not yet on this branch, a74442dbc, touches only this task's kanban folder. No string assignment of KeyBindingProfileName remains in source, samples, tests or user docs; one old workspace note still shows it as history.

The implementer's restatement matches the task, so there is no misread to record. The recorded results cover the fix with a build and six REPL test files, including repl-49. After the merge only the build and audit were recorded, which leaves the merged test run to CI. No new findings.
