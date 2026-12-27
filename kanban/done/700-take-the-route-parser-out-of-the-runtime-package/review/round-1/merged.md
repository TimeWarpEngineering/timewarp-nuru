# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 81b3219dd6233c77220e8a755e22cb9ce4f214a7..17712d36053581624e852a208ea64ed513e1434b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:124

Opportunity (documentation drift). The changelog does not record this breaking removal. Trigger (produced): an app that upgrades and uses a public type that TimeWarp.Nuru.dll used to contain, such as PatternParser, PatternException, ParseException, ParseError, SemanticError, CompiledRoute, RouteMatcher and its subclasses, SyntaxNode, SegmentSyntax or MessageType. Impact: the build breaks with no upgrade note. The sibling removals 685 and 701 both have entries under Unreleased / Removed, and line 125 (701) still describes CompiledRoute as a public type that only lost a property. Fix: add a BREAKING entry for task 700 under Removed. Name the removed public types, say that route patterns are now validated only at build time by the analyzer, and say that SafeExceptionConverter no longer writes routePattern, parseErrors or semanticErrors. Recurrence: a public API diff check at release would catch a missing entry (proposed, not existing).

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/logging.md:180

Opportunity (documentation drift). Guides still tell app authors to call the parser that this change removed from the package. Trigger (produced): a reader copies the sample at documentation/user/features/logging.md:191, `CompiledRoute route = PatternParser.Parse(..., loggerFactory);`, with only `using TimeWarp.Nuru;`. It no longer compiles, and TimeWarp.Nuru.Parsing is IsPackable=false, so there is no package to add. The environment variable table at line 230 gives the same call as the replacement for NURU_LOG_PARSER. documentation/developer/guides/logging.md has identical content. documentation/developer/guides/debugging.md repeats the call at lines 91, 137, 174, 272 and 299. documentation/developer/guides/source-only-packages.md:65 and :71 still say TimeWarp.Nuru compiles the parsing sources and that TimeWarp.Nuru.dll contains the parsing code. Fix: in the user guide, delete the parser logging section and sample, and change the table row to say there is no replacement. In the developer guides, say the samples need a project reference to source/timewarp-nuru-parsing inside this repo. Correct source-only-packages.md so that only the analyzer compiles the sources. Recurrence: compiling the documentation samples would catch this (proposed).

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/ci-tests/Directory.Build.props:54

Opportunity. The task lists as a result that no type is defined in two assemblies, which is what forces most standalone test runs. That holds for the runtime and the analyzer library, but not for the CI assembly. Line 286 now references TimeWarp.Nuru.Parsing, and timewarp-nuru-analyzers.csproj:58 still compiles the same sources, so a Roslyn-hosted generator test added to the multi-mode assembly would still see each public parsing type twice (CS0433). The collision moved from timewarp-nuru to timewarp-nuru-parsing. Trigger (produced): the comments at lines 54-56 and 109-111 still say the types collide with timewarp-nuru's, which is now false, and tests/ci-standalone/run-standalone-tests.cs repeats the CS0433 reason without naming the other assembly. work.md does not say whether the result was reached. Impact: the next person who tries to move generator tests into the multi-mode run looks at the wrong project. Fix: correct both comments to name timewarp-nuru-parsing, and state in work.md Results that the generator tests stay standalone and why. Moving those tests into the multi-mode run is not needed for this fix.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/ci-tests/Directory.Build.props:286

Opportunity (recorded result does not cover the change). This change adds a project reference to the multi-mode CI assembly and takes the parser types out of the runtime that assembly used. That assembly compiles every parser, lexer and routing test together. How to validate records the build and six single-file runs only, and those runs use the folder props or a #:project line, not this file. No recorded command compiled the multi-mode assembly. Two parser files, one lexer file and one routing file represent the whole moved set. The claim that the packaged runtime DLL has no parser names is listed as an expectation, with no recorded command or result. Trigger (produced): a compile error that appears only when all test files share one assembly would first show up in CI. Fix: run the multi-mode phase (`./bin/dev test --phase multi`) and record its result in work.md, and record the command and output used to inspect the packed TimeWarp.Nuru.dll. I did not run these, because the review contract leaves them to the implementer.

## Reviewer summary

Round 1 review of task 700 at 17712d360. The code change is sound, and I found no behavior bug. The runtime package no longer compiles the parser sources. No runtime, REPL, search, daemon or MCP host source still uses the removed types. The exception converter and JSON context lost only the parser-specific parts. I confirmed that RR-parsing-13 no longer holds: each generator call site parses a pattern once and uses that syntax tree, so leaving the generator unchanged is right.

Four suggestions are open, all about what the removal left behind:
- M1: the changelog does not mention that public types were removed.
- M2: user and developer guides still tell app authors to call PatternParser, which the package no longer contains.
- M3: the task's stated result, no type defined in two assemblies, is not met for the CI assembly. The CI comments now blame the wrong assembly, and work.md does not record the outcome.
- M4: the recorded validation does not cover the multi-mode CI assembly, whose references this change edited.

I ran no build, test or audit; this is a review of the diff, the surrounding code and the recorded results. I recorded the M3 misread under Learnings in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
