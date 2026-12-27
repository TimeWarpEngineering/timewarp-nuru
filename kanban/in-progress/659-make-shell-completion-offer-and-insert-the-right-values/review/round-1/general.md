# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b63ba459fb0438121f6fa419b5db49482901d644..fd8dc87cd94152b57d415d6a98d4a9eef63df2ef
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:16

Violation. Without the bash-completion package, the fallback rejoins colon pieces only for the word at the cursor. A colon value in an earlier argument still arrives as three words, although the comment says the index sent to __complete is preserved. Trigger (produced): plain bash, `app connect host:80 la` then Tab, which is the next Tab after this change inserts `host:80`. Checked with one targeted command that sourced the rendered template with a stub app, to see the callback arguments: it received `__complete 5 app connect host : 80 la`, not `__complete 3 app connect host:80 la`. Impact: from reading the emitted TryGetParameterInfo, paramPos is 3 instead of 1, so the second parameter's registered source or enum values are not found. Fix: rejoin colon-split pieces for every word up to the cursor, using COMP_LINE to tell `host:80` from `host : 80`, and reduce cword for each join. Recurrence: add a bare-bash case to completion-30 with a colon value before the cursor word that asserts the index and words the callback receives.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:59

Violation. Candidates are now inserted escaped, but the typed word is still compared in its escaped form with the raw candidate, so completion stops after a partial insert. Trigger (produced): a source returns `two words` and `two wards`. `app tw` then Tab inserts the shared start `two\ w`. Type `o` and press Tab again: the terminal beeps and nothing is inserted. Checked with one targeted command that called the function with the word `two\ w`, which gave an empty COMPREPLY, and one interactive bash session to see what readline inserts. Impact: spaced values that share a start past the space cannot be completed, which is the case the card asks to fix. Fix: remove the shell escaping from the current word before sending it to __complete and before the prefix test, or at least also accept a candidate whose `%q` form starts with the typed word. Do not use eval on the typed text. Recurrence: add a completion-30 case with the current word `two\ w` that expects `two\ words`.

### M3 — Severity: bug — Status: open

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:60

Violation, a regression from this change. Every candidate is escaped with `%q`, but when the directive lacks bit 4 the script also turns on `compopt -o filenames`, and readline then escapes the candidate again. Trigger (produced): a source that returns a spaced value together with a File or Directory candidate. The repo's own fixture does this at tests/timewarp-nuru-tests/completion/completion-29-directive.cs:170-171 with `my notes.txt`. Checked with one interactive plain-bash session, to see what readline inserts, using a stub that returned `two words` and `:0`: `app tw` then Tab inserted `two\\\ words`, and the app received the argument `two\ words` with a literal backslash. Before this change the raw candidate was escaped once, by readline. Impact: the app gets a wrong value or file name. Fix: apply `%q` only when bit 4 is set. When it is clear, leave candidates raw and always set `compopt -o filenames` in that branch, because `_filedir` may not set it when no file matches. Recurrence: add a completion-30 case with directive 0 and a spaced candidate that asserts it is not escaped in COMPREPLY.

## Reviewer notes

Reviewed the full source and test diff, the emitted GetCompletions and TryGetParameterInfo code, the completion handler, all four shell templates, and the recorded results, against the card and the implementer's restatement. The restatement matches the card.

RR-emit-01 is correct. The scaffold already gives both emitters the app's own routes through RoutesInIndexOrder, which applies the per-app endpoint filter, so dropping the extra endpoint list removes only commands the app cannot route. completion-27 covers this for shell completion. The REPL emitter has the same change but no test of its own.

RR-x-02 is correct. The word list is cut once at the start of the emitted method, and TryGetParameterInfo already used only the words before the cursor. The PowerShell template sent the right position and words in all seven cases I tried: cursor at the start of a word, between words, inside a word, at the end of a word, after a quoted word, after a space with a word following, and after an earlier statement on the line.

RR-repl-12 is only partly fixed. A single spaced value and a colon in the current word work in bash, and by the recorded results PowerShell quotes spaced values and suppresses the file fallback. Three bash cases still fail: a colon in an earlier argument without bash-completion (M1), continuing after a partly inserted spaced value (M2), and double escaping when file completion is also on (M3).
