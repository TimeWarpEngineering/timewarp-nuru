# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 14bddfc5d6eedd08205df6df77e3a8d146833a84..ca2376f7a9d0264b2e4f4d4fbdee98d3f6bba221
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: glossary.md:44

Opportunity (documentation drift). The `CompiledRoute` entry said `PatternParser` supplies it to the generator, which is not true. Fixed in a49b6a276: the entry now calls it the public result of `PatternParser.Parse` and says the generator builds its own `SegmentDefinition` records from the parser's syntax tree. The merge of origin/master did not change glossary.md.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: glossary.md:42

Opportunity (documentation drift). The `Token` entry named a type, `TokenType`, that does not exist. Fixed in a49b6a276: it now says `RouteTokenType`, the enum in source/timewarp-nuru-parsing/parsing/lexer/token.cs. The merge of origin/master did not change glossary.md.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: glossary.md:44

Opportunity (documentation drift). The `CompiledRoute` entry says `Segments` contains a `RouteMatcher` for each segment in pattern order, but `Compiler.VisitEndOfOptions` adds no matcher for the `--` separator. Trigger (produced): a pattern that declares `--`, such as `exec -- {*args}`. Impact: a reader could expect an entry for `--` in the list. Fix if the line is edited again: add that the `--` separator has no matcher. Recurrence: none proposed. Wontfix rationale: the glossary does not call the separator a segment, literals, parameters and options are described correctly, and the Design region in compiler.cs states the rule. It is not worth another fix pass.

## Reviewer summary

Round 3 of task 717 is Done, with no open findings and no new ones. I reviewed the delta from ae414c451 to ca2376f7a: the merge of origin/master that resolves the CI conflict, plus kitchen notes.

The only conflicts were the two generated friend lists, source/timewarp-nuru/internals-visible-to.g.cs and source/timewarp-nuru-parsing/internals-visible-to.g.cs. Master (task 715) had deleted them and this branch had edited them. The merge keeps the deletion, which also removes every obsolete grant this task was after. Apart from those two files, the merge commit hand-edits only work.md; the rest came from the automatic merge.

This task's own changes survive the merge: the deleted paths are still gone, the concurrency benchmark and tests/test-apps/Directory.Build.props are still there, and the glossary text is as approved in round 2. A trial merge with the current origin/master, which now includes task 716, has no conflicts, and no file outside kanban refers to a deleted path.

M1 and M2 stay fixed and M3 stays wontfix, so the disposition is still accepted-exceptions. I updated the round count and added a round 3 note in work.md and review/disposition.md, both unstaged for the host. The goal restatement still matches the task.

I ran no build, test or audit. After the merge, work.md records a passing build, nine passing tests in the two consumer-surface generator files, and an audit with 47 checks passed and no failures.

Still to watch: PR 539 has no CI checks reported yet, and its head is 59b3c1389, one kitchen-only commit behind the commit I reviewed. The full test suite has therefore not run on the merged tree.
