# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 617b45851794fbb345b15a6e4b94ed2881269881..379bf32e0f4a5da214e985cf9adcca1fde8d238d
- Round: 2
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

Opportunity (documentation drift). The `CompiledRoute` entry said `PatternParser` supplies it to the generator, which is not true. Fixed in a49b6a276: the entry now calls it the public result of `PatternParser.Parse` and says the generator builds its own `SegmentDefinition` records from the parser's syntax tree. This matches pattern-parser.cs, compiled-route.cs and `PatternStringExtractor.ExtractSegmentsWithErrors`. The `RouteMatcher` entry on the next line still reads correctly.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: glossary.md:42

Opportunity (documentation drift). The `Token` entry named a type, `TokenType`, that does not exist. Fixed in a49b6a276: it now says `RouteTokenType`, the enum in source/timewarp-nuru-parsing/parsing/lexer/token.cs.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: glossary.md:44

Opportunity (documentation drift). The new `CompiledRoute` wording says `Segments` contains a `RouteMatcher` for each segment in pattern order. In the code the end-of-options separator is a segment node (`EndOfOptionsSyntax : SegmentSyntax`), and `Compiler.VisitEndOfOptions` adds no matcher for it. Trigger (produced): a pattern that declares `--`, such as `exec -- {*args}`. Impact: a reader could expect an entry for `--` in the list. Fix if the line is edited again: add that the `--` separator has no matcher. Recurrence: none proposed. Wontfix rationale: the glossary does not call the separator a segment, literals, parameters and options are described correctly, and the Design region in compiler.cs states the rule. It is not worth another fix pass.

## Reviewer summary

Round 2 of task 717 is Done, with no open findings. I reviewed the fix pass from 617b45851 to 379bf32e0. Outside the kanban folder it changes two lines, both in glossary.md.

- M1 is fixed. The CompiledRoute entry now says it is the public result of PatternParser.Parse, and that the generator builds its own SegmentDefinition records from the syntax tree. Both statements match the source.
- M2 is fixed. The Token entry now names RouteTokenType, which is the real enum.
- M3 is a new nit, marked wontfix. The new CompiledRoute wording says Segments has a matcher for each segment, but a `--` separator produces no matcher. The glossary does not call the separator a segment, and compiler.cs states the rule, so I accepted the wording.

The disposition is accepted-exceptions. I wrote review/disposition.md and added the disposition to the Results section of work.md. Both are left unstaged for the host. The goal restatement still matches the task, so there is no misread to record.

I ran no build, test or audit. work.md records a passing build after the fix, and an audit with 48 checks passed, no failures and two warnings that were there before. It records no test run after the fix, which is reasonable for a two-line glossary edit.

Two developer design pages, syntax-rules.md line 367 and tokenization-algorithm.md line 231, still use the old name TokenType. This task did not add those mentions and the card does not name them, so I raised no finding.
