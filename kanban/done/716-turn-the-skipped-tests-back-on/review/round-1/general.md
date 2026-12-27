# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ad63615bb6a229ed47927fdf9b6edc9e8c4df6b3..980440ec180417bac84b12f5eda2f061062d6467
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: wontfix

- Location: tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs:26

Opportunity, existed before this change. Four tests in this file (lines 26, 34, 42, 50) and five in repl-23b-key-binding-profiles-shift-enter.cs (lines 152, 165, 178, 191, 213) are `public static void`, so they never run. Trigger (produced): any run of these files. Jaribu discovers only `public static async Task` methods, and its readme says ordinary `void` methods stay silent. Impact: profile instantiation, name resolution and the default-profile fallback look covered but are not. Checked with `dotnet run tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs`, run because Results reports 11 tests and the file has 15; it ran 11, and none of the four void tests appeared. repl-23b was read, not run. Fix: make the nine methods return Task. Recurrence: a Jaribu analyzer or signature warning for `void` methods in a registered test class. Wontfix here because the card says to change only what it names and these methods are not in the diff; recommend a separate follow-up card.

## Reviewer notes

Reviewed the full diff against the task, the implementer's goal restatement and the recorded Results. The restatement matches the task, so there is no misread to record.

repl-23: all four Skip attributes are gone. `help` is not a REPL command and the welcome message points to `--help`, so the new input is right. `status` is not typed in these tests, the welcome message is null, and the help table is what prints a registered route name, so the assertion fails if a profile does not execute the typed line. The pattern matches the existing help test in repl-09.

repl-16: the deleted comment was obsolete. The file has no Skip attributes, and routing-24 is the regression test for enum option parameters (#387).

routing-41: compared with snapshot 1bd08a7dd. The skip and the equals-sign rewrite were removed by earlier commits, and the `-v=true` regression test is active. The remaining `--json-args -` guard covers a separate stdin case.

The only Skip attribute the search found under tests, outside test-apps, is the literal-tab one in repl-37, which this card does not name. The recorded validation covers all three files. The 11 of 15 test count in repl-23 led to M1, which predates this change and is outside the card. Conclusion: approve with one accepted exception.
