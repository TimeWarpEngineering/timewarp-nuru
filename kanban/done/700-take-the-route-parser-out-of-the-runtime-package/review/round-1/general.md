# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 81b3219dd6233c77220e8a755e22cb9ce4f214a7..17712d36053581624e852a208ea64ed513e1434b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: changelog.md:124

Opportunity (documentation drift). The changelog does not record this breaking removal. Trigger (produced): an app that upgrades and uses a public type that TimeWarp.Nuru.dll used to contain, such as PatternParser, PatternException, ParseException, ParseError, SemanticError, CompiledRoute, RouteMatcher and its subclasses, SyntaxNode, SegmentSyntax or MessageType. Impact: the build breaks with no upgrade note. The sibling removals 685 and 701 both have entries under Unreleased / Removed, and line 125 (701) still describes CompiledRoute as a public type that only lost a property. Fix: add a BREAKING entry for task 700 under Removed. Name the removed public types, say that route patterns are now validated only at build time by the analyzer, and say that SafeExceptionConverter no longer writes routePattern, parseErrors or semanticErrors. Recurrence: a public API diff check at release would catch a missing entry (proposed, not existing).

### M2 — Severity: suggestion — Status: open

- Location: documentation/user/features/logging.md:180

Opportunity (documentation drift). Guides still tell app authors to call the parser that this change removed from the package. Trigger (produced): a reader copies the sample at documentation/user/features/logging.md:191, `CompiledRoute route = PatternParser.Parse(..., loggerFactory);`, with only `using TimeWarp.Nuru;`. It no longer compiles, and TimeWarp.Nuru.Parsing is IsPackable=false, so there is no package to add. The environment variable table at line 230 gives the same call as the replacement for NURU_LOG_PARSER. documentation/developer/guides/logging.md has identical content. documentation/developer/guides/debugging.md repeats the call at lines 91, 137, 174, 272 and 299. documentation/developer/guides/source-only-packages.md:65 and :71 still say TimeWarp.Nuru compiles the parsing sources and that TimeWarp.Nuru.dll contains the parsing code. Fix: in the user guide, delete the parser logging section and sample, and change the table row to say there is no replacement. In the developer guides, say the samples need a project reference to source/timewarp-nuru-parsing inside this repo. Correct source-only-packages.md so that only the analyzer compiles the sources. Recurrence: compiling the documentation samples would catch this (proposed).

### M3 — Severity: suggestion — Status: open

- Location: tests/ci-tests/Directory.Build.props:54

Opportunity. The task lists as a result that no type is defined in two assemblies, which is what forces most standalone test runs. That holds for the runtime and the analyzer library, but not for the CI assembly. Line 286 now references TimeWarp.Nuru.Parsing, and timewarp-nuru-analyzers.csproj:58 still compiles the same sources, so a Roslyn-hosted generator test added to the multi-mode assembly would still see each public parsing type twice (CS0433). The collision moved from timewarp-nuru to timewarp-nuru-parsing. Trigger (produced): the comments at lines 54-56 and 109-111 still say the types collide with timewarp-nuru's, which is now false, and tests/ci-standalone/run-standalone-tests.cs repeats the CS0433 reason without naming the other assembly. work.md does not say whether the result was reached. Impact: the next person who tries to move generator tests into the multi-mode run looks at the wrong project. Fix: correct both comments to name timewarp-nuru-parsing, and state in work.md Results that the generator tests stay standalone and why. Moving those tests into the multi-mode run is not needed for this fix.

### M4 — Severity: suggestion — Status: open

- Location: tests/ci-tests/Directory.Build.props:286

Opportunity (recorded result does not cover the change). This change adds a project reference to the multi-mode CI assembly and takes the parser types out of the runtime that assembly used. That assembly compiles every parser, lexer and routing test together. How to validate records the build and six single-file runs only, and those runs use the folder props or a #:project line, not this file. No recorded command compiled the multi-mode assembly. Two parser files, one lexer file and one routing file represent the whole moved set. The claim that the packaged runtime DLL has no parser names is listed as an expectation, with no recorded command or result. Trigger (produced): a compile error that appears only when all test files share one assembly would first show up in CI. Fix: run the multi-mode phase (`./bin/dev test --phase multi`) and record its result in work.md, and record the command and output used to inspect the packed TimeWarp.Nuru.dll. I did not run these, because the review contract leaves them to the implementer.

## Reviewer notes

I reviewed the diff against master, the task and its restatement, the runtime, analyzer and parsing projects, the test and CI props, the generator call sites, and the documentation that names the removed types.

Correctness: the runtime project drops the parsing sources, and a search of runtime, search, daemon, MCP host, sample and benchmark sources found no remaining use of the removed types. The JSON context and SafeExceptionConverter lose only the parser-specific entries; inner exceptions are still written recursively. The two trimming and AOT suppressions on the converter were removed along with the calls that needed them, and the suppression baseline matches. The friend-assembly file in the parsing project already grants access to run-ci-tests and to the single-file tests I checked.

RR-parsing-12: done. The tests stay in their folders and reference the parsing project, and work.md explains why. That is a reasonable reading of moving them to the parsing project. Compiler, CompiledRoute and the matchers correctly remain because parser tests still call them.

RR-parsing-13: correctly dropped. PatternStringExtractor parses once and converts the returned syntax tree, and each of its four call sites calls it once per pattern.

Conclusion: no behavior bug. Four suggestions are open: a missing changelog entry (M1), guides that call an API the package no longer has (M2), an unmet and unrecorded task result with stale CI comments (M3), and recorded validation that skips the multi-mode CI assembly (M4). The restatement softened the two-assemblies result into a check; I recorded that as a misread in work.md.
