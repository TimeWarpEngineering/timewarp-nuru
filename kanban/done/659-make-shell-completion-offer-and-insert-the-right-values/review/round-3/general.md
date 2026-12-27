# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 25371f944c0be2b49217a1386bbde94a60722d2a..a287875b753755a223f8158357bda9bfc08dcb32
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:18

Violation. Without bash-completion, a colon value in an earlier argument reached __complete as three words and shifted the cursor index. Fixed in round 2: the fallback walks COMP_LINE in order and rejoins colon pieces for every word up to the cursor. completion-30 asserts the callback index and words for both `host:80` and `host : 80`. The merge of origin/master left this code unchanged.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:40

Violation. After Bash inserted the escaped shared start of two spaced values, the next Tab matched nothing. Fixed in round 2: the current word is unescaped with `read`, without eval, before the callback and the prefix filter. completion-30 covers the current word `two\ w`. The merge of origin/master left this code unchanged.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:75

Violation. Candidates were escaped twice when filename completion was also on. Fixed in round 2: `%q` applies only when bit 4 is set, and `compopt -o filenames` is always set in the other branch. completion-30 asserts the raw candidate for directive 0. The merge of origin/master left this code unchanged.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:69

Violation, constructed. In filename mode (bit 4 clear), a colon value loses the part before the colon on the second Tab. Trigger (constructed): a source returns `host:80` and `host:81` together with a File or Directory candidate. `ho` then Tab makes Readline insert `host\:8`; typing `0` and Tab then replaces the whole word with `80`. Impact: the app gets a wrong value. Fix: take colon_prefix from the word before it is unescaped, counting only unescaped colons. Recurrence: a completion-30 case with directive 0 and the current word `host\:8` that expects `host:80`. Wontfix rationale: constructed trigger. The round 2 search of the org's local master checkouts found no source that mixes File or Directory candidates with colon values. Recorded once; does not block.

## Reviewer notes

Reviewed the delta since round 2: the merge of origin/master (bafcc8931) and the kanban commits around it. Compared the branch's added and removed lines against its merge base before and after the merge, and they are identical for source and tests. The remerge diff shows the only hand edit in the merge was the resume note in work.md. Read master's changes to the generator model and app extractor and the current emitter call site: the completion and REPL emitters still get the app's filtered routes, and no caller uses the removed endpoints parameter. Master did not touch the completion folder, the tab completion handler or the completion tests. The commit that changed the recorded master sha is accurate, because the two master commits differ only by kanban file moves. The recorded build, three completion test files and audit cover the merged code, apart from REPL tests, which are left to CI. M1, M2 and M3 stay fixed and M4 stays wontfix. The restatement matches the card. No new finding.
