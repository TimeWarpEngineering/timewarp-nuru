# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 84085994cf075bce689239b30a0dfaa428752f3e..617b45851794fbb345b15a6e4b94ed2881269881
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: glossary.md:44

Opportunity (documentation drift). The new `CompiledRoute` entry says it is "the parsed pattern that `PatternParser` supplies to tooling and the generator". The generator does not use it. `PatternStringExtractor.ExtractSegmentsWithErrors` (source/timewarp-nuru-analyzers/generators/extractors/pattern-string-extractor.cs) calls `new Parser().Parse(...)` and converts the syntax nodes to `SegmentDefinition` records, and its Design region says the syntax tree is used directly. A search of source/ finds no use of `CompiledRoute` or `PatternParser` outside timewarp-nuru-parsing, only one comment in segment-definition.cs. Trigger (produced): a reader looks up how a pattern reaches the generator in the glossary that documentation/developer/overview.md calls canonical. Impact: they are sent to a type that generated dispatch never reads, and the card asked to move only terms that still hold. Fix: say `CompiledRoute` is the public result of `PatternParser.Parse`, with ordered segments, and that the generator builds its own `SegmentDefinition` list from the parser's syntax tree. Check that the `RouteMatcher` entry on the next line still reads correctly after the edit. Recurrence: none proposed; this is a judgment check when a term is moved.

### M2 — Severity: nit — Status: open

- Location: glossary.md:42

Opportunity (documentation drift). The new `Token` entry gives the kind as `TokenType`. No such type exists. The enum is `RouteTokenType` (source/timewarp-nuru-parsing/parsing/lexer/token.cs:13), and the `Token` record's property has the same name. The old name was carried over from the deleted ubiquitous-language.md. Trigger (produced): a reader searches the code for the name in the glossary. Impact: the search finds no such type. Fix: change `TokenType` to `RouteTokenType` in the entry. Recurrence: none proposed.

## Reviewer notes

Scope: the diff 84085994c..617b45851, the task spec, the implementer's restatement and Results, and the RR-surface-12 evidence and disposition in task 643.

Deletions: every path the disposition names is gone. The benchmark and the test-apps marker are kept. The deleted wrappers I opened only forwarded to the CI runner. No tracked file outside kanban still refers to a deleted path, apart from a historical note in nuru-benchmarks.cs about an older script. The solution file, the build-command comment, both audit baselines and both InternalsVisibleTo lists drop only entries for deleted files. The implementer edited the generated grant lists by hand, and work.md explains why: a full regeneration also changes unrelated names.

Test plans: the card asked for them to be read first, and work.md records that. All 87 case names in the lexer plan exist in the lexer tests. Parser 13 covers the `{123abc}` case the plan listed as failing. No executable test was removed.

Glossary: I checked the new entries against the source. The end-of-options, raw catch-all, custom converter and specificity entries hold. The `CompiledRoute` entry (M1) and the `Token` entry (M2) do not.

Links: all the new glossary links resolve. The remaining broken links in the edited files were broken before this change.

Recorded gates: the build, two targeted generator tests and the audit are recorded in work.md and cover a change made of deletions, comments and documentation.

Conclusion: the deletions are sound. Two glossary lines need correcting before approval.
