# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 25371f944c0be2b49217a1386bbde94a60722d2a..a287875b753755a223f8158357bda9bfc08dcb32
- Round: 3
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

Violation. Without bash-completion, a colon value in an earlier argument reached __complete as three words and shifted the cursor index. Fixed in round 2: the fallback walks COMP_LINE in order and rejoins colon pieces for every word up to the cursor. completion-30 asserts the callback index and words for both `host:80` and `host : 80`. The merge of origin/master left this code unchanged.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:40

Violation. After Bash inserted the escaped shared start of two spaced values, the next Tab matched nothing. Fixed in round 2: the current word is unescaped with `read`, without eval, before the callback and the prefix filter. completion-30 covers the current word `two\ w`. The merge of origin/master left this code unchanged.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:75

Violation. Candidates were escaped twice when filename completion was also on. Fixed in round 2: `%q` applies only when bit 4 is set, and `compopt -o filenames` is always set in the other branch. completion-30 asserts the raw candidate for directive 0. The merge of origin/master left this code unchanged.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:69

Violation, constructed. In filename mode (bit 4 clear), a colon value loses the part before the colon on the second Tab. Trigger (constructed): a source returns `host:80` and `host:81` together with a File or Directory candidate. `ho` then Tab makes Readline insert `host\:8`; typing `0` and Tab then replaces the whole word with `80`. Impact: the app gets a wrong value. Fix: take colon_prefix from the word before it is unescaped, counting only unescaped colons. Recurrence: a completion-30 case with directive 0 and the current word `host\:8` that expects `host:80`. Wontfix rationale: constructed trigger. The round 2 search of the org's local master checkouts found no source that mixes File or Directory candidates with colon values. Recorded once; does not block.

## Reviewer summary

Round 3 review of task 659 at a287875b7. It covers the changes since round 2 (851bd5b38): the merge of origin/master at 25371f944 and the kanban commits around it. I found nothing new. M1, M2 and M3 stay fixed, M4 stays wontfix, and nothing is open, so the disposition is still accepted-exceptions.

- **Task code:** the merge did not change it. The added and removed lines under source and tests are identical to those round 2 reviewed. The only hand edit in the merge commit is the resume note in work.md.
- **Overlap with master:** master changed the generator model, the app extractor and the REPL reader. None of that conflicts with this task. Both completion emitters still receive the app's own filtered route list, and no caller of the old emitter signatures remains.
- **Mergeability:** origin/master is two commits ahead, both kanban only, and a trial merge has no conflicts.
- **Restatement:** it matches the card, so there is no misread to record.

I ran no build, tests, audit or runtime probe this round. The record after the merge shows the build passed, completion-27 14/14, completion-29 11/11, completion-30 5/5, and the audit with zero failures. It includes no REPL test run on the merged code, so that part relies on CI.

CI on PR #491 was still running when I last checked: build, samples, test-multi and test-standalone were pending. It runs on 7e75a4e3b, one kanban-only commit behind the reviewed head. The PR should not be called ready until those checks pass.

Two points for the human:
- The changelog has no entry for this fix, while several sibling fixes in the same set have one. I found no rule that requires it and the card does not ask for it, so it is not a finding.
- M4 still needs fixing if anyone writes a completion source that mixes file candidates with colon values.

I updated the review disposition in work.md and review/disposition.md to three rounds. Both are unstaged for the host.
