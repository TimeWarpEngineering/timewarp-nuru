# RR-parsing-13 by grok-4.7 (reviewer-grok)

RR-parsing-13 Revise
The second parse is real. `ExtractSegmentsWithErrors` calls `PatternParser.TryParse` and discards the `CompiledRoute` (`pattern-string-extractor.cs:50-54`), then `new Parser().Parse` on the same string (`:64-65`). `TryParse` already parsed and compiled (`pattern-parser.cs:68-76`). The extractor Design (`pattern-string-extractor.cs:12`) is right that the compiled route is not enough: `OptionMatcher` has no type constraint (`option-matcher.cs:16-26`), while `ParameterMatcher` keeps one.
The compiler is not an unused leftover. Deleting it removes `PatternParser.Parse`, which MCP and the parser tests call. `CompiledRoute.Specificity` is the compiler scale (`compiler.cs:22-28`: literal 100, typed parameter 20, untyped 10). Generated order uses `SpecificityContribution` (`segment-definition.cs:56-63`: literal 1000, both required parameters 100). MCP prints the compiler score (`validate-route-tool.cs:69`). `parser-10-specificity-ranking.cs` compares it and does not order app routes. `TryMatch` is not on the dispatch path; `parser-16-multi-char-short-options.cs:72-90` still calls `OptionMatcher.TryMatch`.
Corrected claim: Opportunity for the duplicate parse only. Return the syntax tree from the first parse. Do not delete `Compiler`, `CompiledRoute`, or the matchers with RR-parsing-12. The compiler score does not decide which route runs; it still feeds MCP and `parser-10`.

ORACLE_RESULT: Done

Status: complete
