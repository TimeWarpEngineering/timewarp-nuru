## Goal (implementer restatement)

- Take the route parser out of the runtime package.
- RR-parsing-12. Confirm first that after tasks 685 and 699 only tests call PatternParser from the runtime package.
- Move the parser tests to the parsing project.
- Remove the Compile Include and the PatternException JSON registrations.
- RR-parsing-13. Return the syntax tree from the first parse so that the generator stops parsing twice.
- Delete Compiler, CompiledRoute and the matchers only if no caller is left.
- Check that no type is defined in two assemblies that tests use together.
- Check each finding against current code, drop unconfirmed parts, change only what the card names and stop before a release.

## Session

Tasks 685 and 699 are done. Only tests call PatternParser. The runtime still compiles the parsing sources and registers PatternException. PatternStringExtractor.ExtractSegmentsWithErrors already calls Parser.Parse once and converts the returned syntax directly. RR-parsing-13 no longer holds, so the generator stays unchanged.

The parser and lexer runfiles now resolve types from TimeWarp.Nuru.Parsing through their folder props. The routing specificity test and combined CI runner reference that project too. Keeping the test paths preserves discovery and friend assembly names. Tests still use CompiledRoute and the matchers through PatternParser, so Compiler and its output types remain.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:37:58Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d56b8fbc-551b-4e7d-b35b-543d62d49cd0, max-turns 80, artifacts verdict.json — 2026-12-27T11:40:25Z

## Results

Removed the route parser and its exception metadata from TimeWarp.Nuru.dll. Parser, lexer and route specificity tests now use the internal parsing project directly. The generator already uses the syntax tree from its first parse. Exception serialization still includes inner exceptions without reflection.

### How to validate

- Smoke by running the build and the six files below together with `./bin/dev test`. Inspect the runtime DLL in the resulting NuGet package.
- Expect valid patterns to preserve specificity, invalid patterns to report diagnostics and nested exceptions to serialize safely. The packaged runtime DLL has no PatternParser, PatternException or CompiledRoute names. The analyzer retains the grammar and the package contains no separate parsing assembly.
- `./bin/dev build` passed with zero warnings or errors.
- `./bin/dev test tests/timewarp-nuru-tests/routing/routing-15-help-route-priority.cs` passed 5 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-01-basic-parameters.cs` passed 4 tests.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-20-raw-catchall.cs` passed 8 tests.
- `./bin/dev test tests/timewarp-nuru-tests/lexer/lexer-01-basic-token-types.cs` passed 21 tests on retry after removing a redundant import and renaming the logging builder in lexer-test-helper.cs (TW0007 and TWA0023). The helper has no standalone guard and runs through lexer tests and CI.
- `./bin/dev test tests/timewarp-nuru-tests/serialization/serialization-01-safe-exception.cs` passed 1 test.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs` passed 7 tests.
- `ganda repo audit --fix` passed 48 checks with no failures. Warnings covered one unreadable live task record and 101 unmatched written paths.

## Learnings

- Misread (review round 1): the task states an outcome, "no type is defined in two assemblies, which is what forces most standalone test runs today". The restatement turned it into a check, "Check that no type is defined in two assemblies that tests use together", and no result was recorded. The runtime no longer shares types with the analyzer library, but the CI assembly now references TimeWarp.Nuru.Parsing, which does. See finding M3.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
