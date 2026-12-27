# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: fd8dc87cd94152b57d415d6a98d4a9eef63df2ef..851bd5b3897bf25cd68154edf90ee4c42f82774c
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:18

Violation. Without bash-completion, a colon value in an earlier argument reached __complete as three words and shifted the cursor index. Fixed: the fallback now walks COMP_LINE in order and rejoins colon pieces for every word up to the cursor. Checked in interactive Bash: `app connect host:80 ho` then Tab sends `__complete 3 app connect host:80 ho`. completion-30 now asserts the callback index and words for both `host:80` and `host : 80`.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:40

Violation. After Bash inserted the escaped shared start of two spaced values, the next Tab matched nothing. Fixed: the current word is unescaped with `read`, without eval, before the callback and the prefix filter. Checked in interactive Bash with `two words` and `two wards`: `tw`, Tab, `o`, Tab passes the one argument `two words`. completion-30 covers the current word `two\ w`.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:75

Violation. Candidates were escaped twice when filename completion was also on. Fixed: `%q` applies only when bit 4 is set, and `compopt -o filenames` is always set in the other branch. Checked in interactive Bash with directive 0: `tw` then Tab passes `two words` with no backslash, with and without the bash-completion package. completion-30 asserts the raw candidate for directive 0.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:69

Violation, constructed. In filename mode (bit 4 clear), a colon value loses the part before the colon on the second Tab. Trigger (constructed): a source returns `host:80` and `host:81` together with a File or Directory candidate. `ho` then Tab makes Readline insert `host\:8`. Typing `0` and Tab decodes the word to `host:80`, so the script strips `host:` from the reply. Readline does not break at an escaped colon, so it replaces the whole word with `80`. Checked with one targeted interactive Bash probe, to see what Readline inserts: the app received `80`, while the round 1 and base scripts gave `host:80`. Impact: the app gets a wrong value. Fix: take colon_prefix from the word before it is unescaped, counting only unescaped colons. Recurrence: a completion-30 case with directive 0 and the current word `host\:8` that expects `host:80`. Wontfix rationale: constructed trigger. A search of the org's local master checkouts found File and Directory candidates only in this repo's completion-29 tests, none with colon values. Recorded once; does not block.

## Reviewer summary

Round 2 review of task 659 at 851bd5b38, covering the round 1 fix pass (3e1718dde). All three round 1 bugs are fixed. I recorded one new nit as wontfix, so nothing is open and the disposition is accepted-exceptions.

I ran the rendered Bash template in interactive Bash 5.3 with a stub app, with and without the bash-completion package. This was a targeted probe for the suspected quoting and index bugs.
- M1: `app connect host:80 ho` now sends cursor index 3 and keeps `host:80` as one word.
- M2: `tw`, Tab, `o`, Tab now completes to the single argument `two words`.
- M3: with file completion on, `two words` arrives without a backslash.
- Real file names with spaces still complete correctly.

The new nit, M4, is a regression from this fix pass. With file completion on and two colon values that share a start (`host:80`, `host:81`), the second Tab drops `host:` and the app receives `80`. The round 1 and base scripts did not do this. It needs a completion source that mixes File or Directory candidates with colon values. A search of the org's local master checkouts found none, so the review rules make it a constructed trigger that does not block. If anyone writes such a source, fix M4 first.

I did not run the build, the test suite or the audit. The recorded results cover this change: build passed, completion-29 11/11, completion-30 5/5, and the audit had zero failures. The test file edits do not weaken any check. The implementer's restatement matches the card, so there is no misread to record.

Remaining risks: the branch is 21 commits behind master. The Bash tests call the completion function directly, so they do not exercise Readline's own insertion.

I added the review disposition to `## Results` in work.md and wrote review/disposition.md. Both are unstaged for the host.
