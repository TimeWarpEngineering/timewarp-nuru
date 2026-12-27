# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b63ba459fb0438121f6fa419b5db49482901d644..fd8dc87cd94152b57d415d6a98d4a9eef63df2ef
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:16

Violation. Without the bash-completion package, the fallback rejoins colon pieces only for the word at the cursor. A colon value in an earlier argument still arrives as three words, although the comment says the index sent to __complete is preserved. Trigger (produced): plain bash, `app connect host:80 la` then Tab, which is the next Tab after this change inserts `host:80`. Checked with one targeted command that sourced the rendered template with a stub app, to see the callback arguments: it received `__complete 5 app connect host : 80 la`, not `__complete 3 app connect host:80 la`. Impact: from reading the emitted TryGetParameterInfo, paramPos is 3 instead of 1, so the second parameter's registered source or enum values are not found. Fix: rejoin colon-split pieces for every word up to the cursor, using COMP_LINE to tell `host:80` from `host : 80`, and reduce cword for each join. Recurrence: add a bare-bash case to completion-30 with a colon value before the cursor word that asserts the index and words the callback receives.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:59

Violation. Candidates are now inserted escaped, but the typed word is still compared in its escaped form with the raw candidate, so completion stops after a partial insert. Trigger (produced): a source returns `two words` and `two wards`. `app tw` then Tab inserts the shared start `two\ w`. Type `o` and press Tab again: the terminal beeps and nothing is inserted. Checked with one targeted command that called the function with the word `two\ w`, which gave an empty COMPREPLY, and one interactive bash session to see what readline inserts. Impact: spaced values that share a start past the space cannot be completed, which is the case the card asks to fix. Fix: remove the shell escaping from the current word before sending it to __complete and before the prefix test, or at least also accept a candidate whose `%q` form starts with the typed word. Do not use eval on the typed text. Recurrence: add a completion-30 case with the current word `two\ w` that expects `two\ words`.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:60

Violation, a regression from this change. Every candidate is escaped with `%q`, but when the directive lacks bit 4 the script also turns on `compopt -o filenames`, and readline then escapes the candidate again. Trigger (produced): a source that returns a spaced value together with a File or Directory candidate. The repo's own fixture does this at tests/timewarp-nuru-tests/completion/completion-29-directive.cs:170-171 with `my notes.txt`. Checked with one interactive plain-bash session, to see what readline inserts, using a stub that returned `two words` and `:0`: `app tw` then Tab inserted `two\\\ words`, and the app received the argument `two\ words` with a literal backslash. Before this change the raw candidate was escaped once, by readline. Impact: the app gets a wrong value or file name. Fix: apply `%q` only when bit 4 is set. When it is clear, leave candidates raw and always set `compopt -o filenames` in that branch, because `_filedir` may not set it when no file matches. Recurrence: add a completion-30 case with directive 0 and a spaced candidate that asserts it is not escaped in COMPREPLY.

## Reviewer summary

Round 1 review of task 659 at fd8dc87cd. Two of the three card items are fixed: completion no longer offers commands the app cannot route, and the word list is cut at the cursor. The third item, inserting values with spaces and colons, is only partly fixed in bash. I found three bugs, all in bash-completion-dynamic.sh, and ran the rendered template to confirm each one.

- M1: without the bash-completion package, a colon in an earlier argument shifts the cursor index sent to the app.
- M2: after bash inserts the shared start of two spaced values, the next Tab finds nothing.
- M3: when file completion is also on, a spaced value is escaped twice and reaches the app with a backslash in it. This is a regression.

The implementer's restatement matches the card, so I recorded no misread. I did not run the build, the test suite or the audit. The recorded results cover the build, the two completion test files (14/14 and 4/4) and the audit. They do not include a REPL test run, so the REPL emitter change relies on the build and CI.

My checks:
- A non-interactive bash run of the rendered template, for M1 and M2.
- Two interactive bash sessions, for M2 and M3.
- A PowerShell TabExpansion2 run over seven cursor positions, to check the new position logic. It showed no problem.

An earlier version of the bash and PowerShell probe that wrote scratch files was denied. I replaced it with checks that wrote no scratch files of their own.

Remaining risks: the PowerShell test returns early and counts as passed when pwsh is not installed. zsh and fish are not installed here, so I only read those templates, which this change does not touch.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
