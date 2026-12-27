## Goal (implementer restatement)

- Take the route parser out of the runtime package.
- RR-parsing-12. Confirm first that after tasks 685 and 699 only tests call PatternParser from the runtime package.
- Move the parser tests to the parsing project.
- Remove the Compile Include and the PatternException JSON registrations.
- RR-parsing-13. Return the syntax tree from the first parse so that the generator stops parsing twice.
- Delete Compiler, CompiledRoute and the matchers only if no caller is left.
- One result is that no type is defined in two assemblies, which is what forces most standalone test runs today.
- Check each finding against current code, drop unconfirmed parts, change only what the card names and stop before a release.

## Session

Tasks 685 and 699 are done. Only tests call PatternParser. The runtime still compiles the parsing sources and registers PatternException. PatternStringExtractor.ExtractSegmentsWithErrors already calls Parser.Parse once and converts the returned syntax directly. RR-parsing-13 no longer holds, so the generator stays unchanged.

The parser and lexer runfiles now resolve types from TimeWarp.Nuru.Parsing through their folder props. The routing specificity test and combined CI runner reference that project too. Keeping the test paths preserves discovery and friend assembly names. Tests still use CompiledRoute and the matchers through PatternParser, so Compiler and its output types remain.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:37:58Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d56b8fbc-551b-4e7d-b35b-543d62d49cd0, max-turns 80, artifacts verdict.json — 2026-12-27T11:40:25Z

Round 1 fix pass covers the breaking change notice, parser guidance, CI comments and multi-mode and package checks.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:55:39Z

Round 2 fix pass addresses M5 in the ten Roslyn-hosted generator tests. The CI props document the multi-mode parsing type collision.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:03:41Z

## Results

Removed the route parser and its exception metadata from TimeWarp.Nuru.dll. Parser, lexer and route specificity tests now use the internal parsing project directly. The generator already uses the syntax tree from its first parse. Exception serialization still includes inner exceptions without reflection.

The runtime and analyzer no longer share parser types. The broader goal of eliminating duplicate types across test dependencies remains unmet. Roslyn-hosted generator tests still run standalone because referencing the analyzer as a library alongside the multi-mode suite’s TimeWarp.Nuru.Parsing reference would expose the same parsing types twice (CS0433).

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

#### Round 1 fixes

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test --phase multi` compiled the combined suite and passed 2,440 tests with five skipped and zero failures. The first run lacked zsh and initially lacked the Debug build task DLL used by the stdin harness. The suite built that DLL later. A whole-suite bubblewrap retry restricted /dev/null. The passing run exposed Arch zsh 5.9.2 through a temporary PATH wrapper using bubblewrap only for zsh, with device access preserved.
- `tests/ci-standalone/run-standalone-tests.cs` is the CI runner, with no `#if !JARIBU_MULTI` guard. Only its comment changed. CI runs the standalone phase.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices covering active task 695, one unreadable live task record and 101 unmatched written paths.
- Inspect the package with the commands below. The runtime printed `no matches`. The analyzer printed `CompiledRoute`, `PatternException` and `PatternParser`. The archive count was `0`, and `cmp` exited 0 with no output.

```bash
pkg=artifacts/packages/TimeWarp.Nuru.4.0.0-beta.32.nupkg
for dll in lib/net11.0/TimeWarp.Nuru.dll analyzers/dotnet/cs/TimeWarp.Nuru.Analyzers.dll; do
  echo "$dll"
  unzip -p "$pkg" "$dll" | strings | grep -Ex 'PatternParser|PatternException|CompiledRoute' || echo 'no matches'
done
unzip -Z1 "$pkg" | grep -c 'TimeWarp.Nuru.Parsing.dll'
unzip -p "$pkg" lib/net11.0/TimeWarp.Nuru.dll | cmp - source/timewarp-nuru/bin/Release/net11.0/TimeWarp.Nuru.dll
```

#### Round 2 fixes

- Smoke with `git grep -nE "timewarp-nuru \(CS0433\)|timewarp-nuru's parsing" -- tests`. Expect no matches. The search returned none.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-{63,65,67,68,69,72,72b,75,76,80}-*.cs` passed all ten files in one sequential run.
  - `tests/timewarp-nuru-tests/generator/generator-63-telemetry-without-logging-using.cs` passed 2 tests.
  - `tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs` passed 3 tests.
  - `tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs` passed 11 tests.
  - `tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs` passed 8 tests.
  - `tests/timewarp-nuru-tests/generator/generator-69-endpoint-constructor-logger-warning.cs` passed 7 tests.
  - `tests/timewarp-nuru-tests/generator/generator-72-run-async-not-intercepted-diagnostic.cs` passed 9 tests.
  - `tests/timewarp-nuru-tests/generator/generator-72b-run-async-not-intercepted-closures.cs` passed 10 tests.
  - `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
  - `tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs` passed 5 tests.
  - `tests/timewarp-nuru-tests/generator/generator-80-startup-work-omission.cs` passed 4 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices about active task 703, one unreadable live task record and 101 unmatched written paths.

### Review disposition

- Outcome is accepted-exceptions after 3 rounds with the general reviewer at effort 2.
- Final counts are 4 suggestions fixed (M1 to M4), 1 nit fixed (M5), 1 nit wontfix (M6) and 0 open.
- M6 covers `generator-78-member-and-type-names.cs` lines 14 and 19, which still give CS0433 as the reason for the reference filter. The filter is correct and only the stated reason is out of date. Correct it the next time that file changes.
- See `review/review-framework.md`, `review/round-3/merged.md` and `review/disposition.md`.

## Learnings

- Misread (review round 1): the task states an outcome, "no type is defined in two assemblies, which is what forces most standalone test runs today". The restatement turned it into a check, "Check that no type is defined in two assemblies that tests use together", and no result was recorded. The runtime no longer shares types with the analyzer library, but the CI assembly now references TimeWarp.Nuru.Parsing, which does. See finding M3.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M5
- Round 3: Done
