# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 84085994cf075bce689239b30a0dfaa428752f3e..617b45851794fbb345b15a6e4b94ed2881269881
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: glossary.md:44

Opportunity (documentation drift). The new `CompiledRoute` entry says it is "the parsed pattern that `PatternParser` supplies to tooling and the generator". The generator does not use it. `PatternStringExtractor.ExtractSegmentsWithErrors` (source/timewarp-nuru-analyzers/generators/extractors/pattern-string-extractor.cs) calls `new Parser().Parse(...)` and converts the syntax nodes to `SegmentDefinition` records, and its Design region says the syntax tree is used directly. A search of source/ finds no use of `CompiledRoute` or `PatternParser` outside timewarp-nuru-parsing, only one comment in segment-definition.cs. Trigger (produced): a reader looks up how a pattern reaches the generator in the glossary that documentation/developer/overview.md calls canonical. Impact: they are sent to a type that generated dispatch never reads, and the card asked to move only terms that still hold. Fix: say `CompiledRoute` is the public result of `PatternParser.Parse`, with ordered segments, and that the generator builds its own `SegmentDefinition` list from the parser's syntax tree. Check that the `RouteMatcher` entry on the next line still reads correctly after the edit. Recurrence: none proposed; this is a judgment check when a term is moved.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: glossary.md:42

Opportunity (documentation drift). The new `Token` entry gives the kind as `TokenType`. No such type exists. The enum is `RouteTokenType` (source/timewarp-nuru-parsing/parsing/lexer/token.cs:13), and the `Token` record's property has the same name. The old name was carried over from the deleted ubiquitous-language.md. Trigger (produced): a reader searches the code for the name in the glossary. Impact: the search finds no such type. Fix: change `TokenType` to `RouteTokenType` in the entry. Recurrence: none proposed.

## Reviewer summary

I reviewed task 717 at 617b45851 against its merge base 84085994c. The change deletes 16,622 lines and adds 94.

The deletions match the card and the RR-surface-12 disposition from task 643. The workspace reports, four remaining run-*.cs wrappers, delegates test app, Roslynk trial, test plans and both developer glossaries are gone. The fifth wrapper and test-mcp-server.cs were already gone, and work.md says so. benchmark-daemon-concurrency.cs and tests/test-apps/Directory.Build.props are kept, as required. I found no live reference outside kanban to a deleted path, and the change breaks no relative link in the edited documents. The goal restatement matches the task, so there is no misread to record.

Two of the new root glossary entries do not match the code, although the card asks to move only terms that still hold:
- M1: the CompiledRoute entry says the generator receives a CompiledRoute from PatternParser. It does not.
- M2: the Token entry names an enum, TokenType, that does not exist.

Both are one-line edits to glossary.md. The result is Blocked for a fix pass on M1 and M2.

I ran no build, test or audit. I read the recorded results: the build passed, two targeted generator tests passed, and the audit passed 48 checks with two warnings. The checks I ran were read-only searches, a relative-link check on the changed Markdown files, and a search confirming that all 87 case names in the lexer plan still exist in the lexer tests.

Several links in debugging.md and the two overview pages were already broken before this change. They are outside this card.

## Reviewer detail

fix pass needed for open findings M1, M2
