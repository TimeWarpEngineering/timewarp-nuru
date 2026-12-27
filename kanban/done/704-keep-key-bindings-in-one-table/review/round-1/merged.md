# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 71c152a9019bddb75649f8cd3bcbb62b53392492..c19cde6202ccffe0a9965292bd3e4d2717c66f1e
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
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/repl-session.cs:215

Violation. `key-bindings` can now end the REPL with an unhandled exception. Trigger (produced: a malformed config file): stdin is piped or EnableArrowHistory is false, no profile is set in code, and ./.nuru/keybindings.json, ~/.nuru/keybindings.json or NURU_KEYBINDINGS is invalid. In that mode the session reads whole lines and never builds a ReplConsoleReader, so the bad file is harmless until the user types `key-bindings`. GetConsoleReader() then builds the reader, KeyBindingConfigLoader throws KeyBindingConfigException, and nothing catches it: HandleReplBuiltIn runs outside the ExecuteCommandAsync boundary, and the catch in ShowKeyBindings covers only ArgumentException and starts after the reader is built. On master this path printed the Default catalog. Because the reader is built before the arguments are parsed, `key-bindings --profile Default` and a usage error such as `key-bindings --nope` fail too, although neither needs the active bindings. Impact: a listing command aborts a piped session, and the documented contract that a bad argument prints usage and leaves the REPL running is broken. Fix: build the reader only when no profile was given (for example pass a Func<ReplConsoleReader> to ShowKeyBindings and call it in the `profile is null` branch), and catch KeyBindingConfigException there, writing its message to the error stream. Recurrence: a test with IsInputRedirected true and an invalid NURU_KEYBINDINGS file that runs `key-bindings`, `key-bindings --profile Default` and `exit`, and expects the config error, the Default listing and a normal goodbye. Found by reading the code; not reproduced by running it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/key-bindings/key-binding-catalog.cs:204

Opportunity. The active listing now needs a description for every registered action, but nothing enforces it. Before this change only actions bound by a built-in profile were looked up in Functions, and EnsureTable checked exactly those. RenderActive can now pass any name from KeyBindingActionRegistry.GetAvailableActions(), and Filter indexes Functions[assignment.Function] directly. Trigger: someone registers a new action without adding a description, and a JSON or custom profile binds it. Impact: `key-bindings` throws KeyNotFoundException, which ShowKeyBindings does not catch, so the REPL ends. All current actions have descriptions (I compared the two name lists), so nothing fails today. This is the drift the card set out to remove. RenderActive also does not call EnsureTable itself, so a profile that never uses Bind skips the check. Fix: in EnsureTable, also loop over KeyBindingActionRegistry.GetAvailableActions() and throw when Functions lacks the name, and call EnsureTable from RenderActive. Recurrence: that check fails any test that uses the catalog as soon as a description is missing.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:82

Opportunity. The breaking API change is missing from the changelog. The implementation commit is marked `fix!`: ReplOptions.KeyBindingProfileName changes from string to the KeyBindingProfileName enum, ReplOptions.KeyBindingProfile changes from object? to IKeyBindingProfile?, and the public KeyBindingConfigLoader.ResolveStartupProfile changes its parameter types and names. The [Unreleased] section already records the other breaking changes from this review series (685 and 700) and even parameter renames, but has nothing for 704. Trigger: a consumer upgrades with `options.KeyBindingProfileName = "Emacs"` and gets a compile error with no migration note. Impact: only work.md says how to migrate. Fix: add a BREAKING entry under Changed (704) that says to replace the string with KeyBindingProfileName.Emacs and so on, and that `key-bindings` now lists the effective custom or JSON profile. Recurrence: none proposed.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/repl/key-bindings/key-binding-catalog.assignments.cs:77

Opportunity. The new KillLineToRing description, "Save the deleted text in the kill ring.", does not say what the key deletes. HandleKillLineToRingAsync deletes from the cursor to the end of the line and saves that text; HandleKillLineAsync simply calls it, and KillLine is described as "Delete from the cursor to the end of the line." Trigger: the smoke case in work.md, where a JSON profile binds Ctrl+A to KillLineToRing and the user runs `key-bindings`. Impact: the Description column leaves the user guessing what the chord does. Fix: use text such as "Delete from the cursor to the end of the line and save it in the kill ring." Recurrence: none needed.

## Reviewer summary

Round 1 review of task 704 at c19cde620. The change does what the card asks:
- The four handler dictionaries are gone, and the built-in profiles bind from the catalog through KeyBindingActionRegistry.
- `key-bindings` lists the reader's effective bindings, including custom and JSON profiles.
- ReplOptions uses IKeyBindingProfile and a KeyBindingProfileName enum.

The implementer's restatement matches the task, so there is no misread to record.

Four findings are open:
- M1 (bug): with piped stdin or EnableArrowHistory=false, an invalid keybindings.json now makes any `key-bindings` command throw out of the REPL. On master it printed the listing.
- M2 (suggestion): nothing checks that every registered action has a description, and the active listing now depends on that.
- M3 (suggestion): the breaking ReplOptions change has no changelog entry.
- M4 (nit): the KillLineToRing description does not say what it deletes.

I ran no build, tests or audit. I read the diff, the surrounding code and the recorded results, and compared registry names with catalog descriptions using a text search; all of them are covered today. M1 comes from reading the code path and was not reproduced by running it. The recorded test run covers repl-23, 23b, 24, 46b and 47. It does not include repl-49-redirected-input, which exercises the session path M1 touches.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
