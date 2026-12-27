# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7f61d7f945991910513329ce9cf7a31713067221..a07e82bf83877279f46efec9ca83f7a358ad8ee0
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-parsing/parsing/parser/parser.segments.cs:129

Violation. ParseParameter raises UnbalancedBracesError (NURU_P002) whenever the next token is not '}', not only when the closing brace is missing. The task says to raise NURU_P002 where a closing brace is missing. Trigger (produced: ordinary mistakes when typing a route): 'greet {name=World}', 'greet {first name}', 'greet {tags:int[]}' and 'greet {name:string:x}' all have balanced braces. Checked with one targeted command, a scratch runfile calling PatternParser.TryParse, because the branch looked too broad: all four return 'Unbalanced braces in route pattern: ...', and three also return a stray "Unexpected '}'" error. Impact: the message is false, and the position now covers the parameter start instead of the offending token. Before this change the parser reported "Expected '}'" with the found token (NURU_P006), which was accurate. Fix: when the next token is not '}', look ahead from the current token. If a RightBrace comes before the next LeftBrace or the end of input, keep the old Consume(RouteTokenType.RightBrace, "Expected '}'") path so NURU_P006 names the bad token. Otherwise raise UnbalancedBracesError. 'deploy {env', 'deploy {env --force' and 'deploy {env {tag}' must stay NURU_P002. Recurrence: add parser-12 cases for a balanced pattern with an extra token (UnexpectedTokenError and no UnbalancedBracesError) and for 'deploy {env {tag}' (UnbalancedBracesError).

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-analyzers/generators/models/service-extraction-result.cs:38

Opportunity. This change made ServiceExtractionResult.Merge dead. Its only caller was ServiceExtractor.ExtractFromChain, which this commit deleted; a search of source, tests, tools and benchmarks finds no '.Merge(' call. Trigger: any reader of the model. Impact: the task that removes dead generator code leaves a new unused public member and a Design line describing it. Task 702 does not name this member. Fix: delete Merge and the Design line '`Merge` concatenates services, extension calls and HttpClient configurations.' Keep EmptyServiceExtractionResult, which is still used. Recurrence: search for callers of each member that a deleted method called.

### M3 — Severity: suggestion — Status: open

- Location: changelog.md:29

Opportunity. The changelog has no entry for the consumer-visible changes, although its Unreleased section records comparable analyzer changes and API removals (for example NURU_I002, NURU_H010 and the task 685 removals). Trigger: a consumer upgrading, or whoever cuts the next release. Impact: NURU_I001 now warns on untraced RunReplAsync calls, which fails warnings-as-errors builds. A missing closing brace changes from NURU_P006 to NURU_P002. NURU_P003, the public InvalidOptionFormatError and the public CompiledRoute.RepeatedOptions are gone. work.md notes that the two public removals can affect outside callers, but nothing tells them. Fix: extend the NURU_I001 entry to cover RunReplAsync, or add one for 701. Add a Changed line for NURU_P002 and a Removed line for NURU_P003, InvalidOptionFormatError and CompiledRoute.RepeatedOptions. Recurrence: none needed beyond the existing changelog practice.

### M4 — Severity: nit — Status: open

- Location: documentation/posts/presentations/presentation-source-generator-architecture.md:79

Opportunity, documentation drift. The architecture presentation's file tree lists 'map-locator.cs  Find Map() calls', a file this change deletes. Trigger: a reader following the tree to learn how Map() is found. Impact: it points to a missing file and repeats the misconception that RR-gen-model-07 set out to remove. Fix: delete that line, make run-async-locator.cs the last branch of the tree, and describe it as finding RunAsync() and RunReplAsync() calls. Recurrence: search documentation for the file names when deleting source files.

## Reviewer notes

Reviewed the full diff 7f61d7f94..a07e82bf8 against the task, the implementer's restatement, and the task 643 evidence (the RR-extract-13 challenge list plus the RR-parsing-15, RR-gen-model-06 and RR-gen-model-07 findings).

Deletions: searched for every named removed member and all 22 locator class names. No live code reference remains. The 6 remaining log messages are the 6 the code uses. Interpret, InterpretTopLevelStatements, AnalyzableMethods, IsServiceTypeRegistered, WithAlias and the single-item WithImplements are kept, as the challenge requires. PipelineDefinition: null and Order: 0 in RouteDefinitionBuilder match the previous effective values. One new orphan, ServiceExtractionResult.Merge, is M2.

NURU_I001: the locator accepts both names, traced sites are keyed by method name and site, and both existing trace paths (statement walk and field calls) already record RunReplAsync sites. The new test covers a traced REPL call, a traced RunAsync call and an untraced conditional REPL call. A traced RunReplAsync on an app without AddRepl() still gets no warning. That is outside the requested fix, and the runtime message already names AddRepl(), so it is not a finding.

Parser: the missing-brace branch is too broad and mislabels balanced patterns (M1). Span and message are correct when the brace really is missing.

HandlerValidator: the merged DetectClosures uses AnonymousFunctionExpressionSyntax.Body, and walking DescendantNodesAndSelf from a block adds no identifiers, so anonymous methods behave as before. A test now covers that case.

Docs: the NURU_P002 and NURU_P003 edits match the code apart from M1. The changelog is missing entries (M3) and one presentation lists a deleted file (M4).

Recorded gates: a clean build, four targeted test files and the audit are recorded in work.md. The full suite and generator-72b are not, so CI must cover them. The restatement matches the task, so there is no misread to record.
