# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 14bddfc5d6eedd08205df6df77e3a8d146833a84..ca2376f7a9d0264b2e4f4d4fbdee98d3f6bba221
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: glossary.md:44

Opportunity (documentation drift). The `CompiledRoute` entry said `PatternParser` supplies it to the generator, which is not true. Fixed in a49b6a276: the entry now calls it the public result of `PatternParser.Parse` and says the generator builds its own `SegmentDefinition` records from the parser's syntax tree. The merge of origin/master did not change glossary.md.

### M2 — Severity: nit — Status: fixed

- Location: glossary.md:42

Opportunity (documentation drift). The `Token` entry named a type, `TokenType`, that does not exist. Fixed in a49b6a276: it now says `RouteTokenType`, the enum in source/timewarp-nuru-parsing/parsing/lexer/token.cs. The merge of origin/master did not change glossary.md.

### M3 — Severity: nit — Status: wontfix

- Location: glossary.md:44

Opportunity (documentation drift). The `CompiledRoute` entry says `Segments` contains a `RouteMatcher` for each segment in pattern order, but `Compiler.VisitEndOfOptions` adds no matcher for the `--` separator. Trigger (produced): a pattern that declares `--`, such as `exec -- {*args}`. Impact: a reader could expect an entry for `--` in the list. Fix if the line is edited again: add that the `--` separator has no matcher. Recurrence: none proposed. Wontfix rationale: the glossary does not call the separator a segment, literals, parameters and options are described correctly, and the Design region in compiler.cs states the rule. It is not worth another fix pass.

## Reviewer notes

Scope: the delta ae414c451..ca2376f7a, which is the merge commit 59b3c1389 and one kitchen commit.

Conflict resolution: a remerge diff shows the merge commit differs from the automatic merge in three files only. Two are the generated friend lists, deleted as on master. The third is work.md. The runtime and parsing projects each keep a hand-written internals-visible-to.cs that grants access only to TimeWarp.Nuru.Tests, as work.md says.

Task changes after the merge: compared with 14bddfc5d, the branch still carries the card's deletions, the glossary move, the audit baseline cleanup and the build-command.cs comment edit. The concurrency benchmark and the test-apps marker remain. A search outside kanban finds no reference to a deleted path, to the removed friend lists or to their generator.

Current master: a trial merge with origin/master, now including task 716, has no conflicts. It brings in two REPL test file changes that do not touch this work.

Earlier findings: glossary.md is unchanged since round 2, so M1 and M2 stay fixed and M3 stays wontfix.

Recorded gates: work.md records a passing build, two consumer-surface generator test files and an audit after the merge. That covers this resolution. PR 539 has no CI checks reported yet, so the full suite is left to CI.

Goal check: the restatement matches the task.

Conclusion: approved, no new findings.
