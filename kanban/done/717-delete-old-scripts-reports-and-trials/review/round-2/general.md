# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 617b45851794fbb345b15a6e4b94ed2881269881..379bf32e0f4a5da214e985cf9adcca1fde8d238d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: glossary.md:44

Opportunity (documentation drift). The `CompiledRoute` entry said `PatternParser` supplies it to the generator, which is not true. Fixed in a49b6a276: the entry now calls it the public result of `PatternParser.Parse` and says the generator builds its own `SegmentDefinition` records from the parser's syntax tree. This matches pattern-parser.cs, compiled-route.cs and `PatternStringExtractor.ExtractSegmentsWithErrors`. The `RouteMatcher` entry on the next line still reads correctly.

### M2 — Severity: nit — Status: fixed

- Location: glossary.md:42

Opportunity (documentation drift). The `Token` entry named a type, `TokenType`, that does not exist. Fixed in a49b6a276: it now says `RouteTokenType`, the enum in source/timewarp-nuru-parsing/parsing/lexer/token.cs.

### M3 — Severity: nit — Status: wontfix

- Location: glossary.md:44

Opportunity (documentation drift). The new `CompiledRoute` wording says `Segments` contains a `RouteMatcher` for each segment in pattern order. In the code the end-of-options separator is a segment node (`EndOfOptionsSyntax : SegmentSyntax`), and `Compiler.VisitEndOfOptions` adds no matcher for it. Trigger (produced): a pattern that declares `--`, such as `exec -- {*args}`. Impact: a reader could expect an entry for `--` in the list. Fix if the line is edited again: add that the `--` separator has no matcher. Recurrence: none proposed. Wontfix rationale: the glossary does not call the separator a segment, literals, parameters and options are described correctly, and the Design region in compiler.cs states the rule. It is not worth another fix pass.

## Reviewer notes

Scope: the fix delta 617b45851..379bf32e0. Outside kanban it changes only two lines of glossary.md.

Earlier findings: I compared both edited entries with the source. `RouteTokenType` is the enum in token.cs. `PatternParser.Parse` returns a `CompiledRoute` whose `Segments` is a list of `RouteMatcher` in pattern order. The generator calls the parser directly and converts the syntax nodes to `SegmentDefinition` records. M1 and M2 are fixed, and the neighbouring `RouteMatcher` entry still holds.

New defects: one nit, M3. The new wording does not mention that a `--` separator produces no matcher. I accepted it as wontfix with the rationale recorded.

Recorded gates: work.md records a passing build and audit after the fix, and says no test files changed. That covers a glossary-only edit.

Goal check: the restatement matches the task.

Outside this card: two developer design pages still use the old name `TokenType`. This task did not introduce those mentions.

Conclusion: approved with one accepted nit.
