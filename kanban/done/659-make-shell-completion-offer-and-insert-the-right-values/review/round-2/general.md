# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: fd8dc87cd94152b57d415d6a98d4a9eef63df2ef..851bd5b3897bf25cd68154edf90ee4c42f82774c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:18

Violation. Without bash-completion, a colon value in an earlier argument reached __complete as three words and shifted the cursor index. Fixed: the fallback now walks COMP_LINE in order and rejoins colon pieces for every word up to the cursor. Checked in interactive Bash: `app connect host:80 ho` then Tab sends `__complete 3 app connect host:80 ho`. completion-30 now asserts the callback index and words for both `host:80` and `host : 80`.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:40

Violation. After Bash inserted the escaped shared start of two spaced values, the next Tab matched nothing. Fixed: the current word is unescaped with `read`, without eval, before the callback and the prefix filter. Checked in interactive Bash with `two words` and `two wards`: `tw`, Tab, `o`, Tab passes the one argument `two words`. completion-30 covers the current word `two\ w`.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:75

Violation. Candidates were escaped twice when filename completion was also on. Fixed: `%q` applies only when bit 4 is set, and `compopt -o filenames` is always set in the other branch. Checked in interactive Bash with directive 0: `tw` then Tab passes `two words` with no backslash, with and without the bash-completion package. completion-30 asserts the raw candidate for directive 0.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:69

Violation, constructed. In filename mode (bit 4 clear), a colon value loses the part before the colon on the second Tab. Trigger (constructed): a source returns `host:80` and `host:81` together with a File or Directory candidate. `ho` then Tab makes Readline insert `host\:8`. Typing `0` and Tab decodes the word to `host:80`, so the script strips `host:` from the reply. Readline does not break at an escaped colon, so it replaces the whole word with `80`. Checked with one targeted interactive Bash probe, to see what Readline inserts: the app received `80`, while the round 1 and base scripts gave `host:80`. Impact: the app gets a wrong value. Fix: take colon_prefix from the word before it is unescaped, counting only unescaped colons. Recurrence: a completion-30 case with directive 0 and the current word `host\:8` that expects `host:80`. Wontfix rationale: constructed trigger. A search of the org's local master checkouts found File and Directory candidates only in this repo's completion-29 tests, none with colon values. Recorded once; does not block.

## Reviewer notes

Reviewed the round 1 fix commit 3e1718dde: the Bash completion template, the completion-29 and completion-30 test edits, and the updated Results record. Rechecked M1, M2 and M3 by reading the code and by driving the rendered template in interactive Bash, with and without the bash-completion package. All three are fixed. Compared the new template with the round 1 and base versions for colon values, a trailing colon and real file names with spaces. The only regression is M4, where a colon value loses its prefix in filename mode. No org repo has a source that triggers it, so it is a constructed nit marked wontfix. The completion-29 edit is a rename and an expression lambda for analyzer rules, and its assertions are unchanged. The completion-30 edits tighten the checks. The recorded build, test and audit results cover the change. The implementer's restatement matches the card.
