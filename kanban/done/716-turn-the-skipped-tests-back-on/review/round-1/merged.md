# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ad63615bb6a229ed47927fdf9b6edc9e8c4df6b3..980440ec180417bac84b12f5eda2f061062d6467
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs:26

Opportunity, existed before this change. Four tests in this file (lines 26, 34, 42, 50) and five in repl-23b-key-binding-profiles-shift-enter.cs (lines 152, 165, 178, 191, 213) are `public static void`, so they never run. Trigger (produced): any run of these files. Jaribu discovers only `public static async Task` methods, and its readme says ordinary `void` methods stay silent. Impact: profile instantiation, name resolution and the default-profile fallback look covered but are not. Checked with `dotnet run tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs`, run because Results reports 11 tests and the file has 15; it ran 11, and none of the four void tests appeared. repl-23b was read, not run. Fix: make the nine methods return Task. Recurrence: a Jaribu analyzer or signature warning for `void` methods in a registered test class. Wontfix here because the card says to change only what it names and these methods are not in the diff; recommend a separate follow-up card.

## Reviewer summary

The change does what the card asks, and no finding is open. The four skipped key-binding profile tests (Default, Emacs, Vi, VSCode) run again, and the old #387 skip note is gone from repl-16.

The card's fifth test and the argv rewrite in routing-41 were already dealt with on the base branch by commits 30afc4723 and df9853089. Leaving that file alone was correct, and Results says so.

The four tests now type `--help` instead of `help`, and look for a registered `status` command instead of `Commands:`. This does not weaken them. `--help` is the form the REPL welcome message gives, `status` is never typed, and it can only appear if the help output was printed.

I recorded one suggestion as wontfix because it existed before this task and the card limits the change to what it names. Nine `public static void` tests in repl-23 and repl-23b never run, because Jaribu only discovers `Task` methods and ignores `void` ones without a warning. No follow-up card exists yet, so I recommend filing one.

I ran one targeted command, `dotnet run tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs`, because Results reports 11 tests and the file has 15. It passed 11/11, including the four re-enabled tests. I did not run a build, the full test suite or an audit; those rest on the implementer's record. The review disposition is in the Results section of work.md, left unstaged.
