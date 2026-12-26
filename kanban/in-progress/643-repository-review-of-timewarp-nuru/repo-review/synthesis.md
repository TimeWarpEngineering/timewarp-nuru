# Synthesis

- Reviewer: claude-opus-5-6 / b6fb1e28-b71e-4054-8dbf-ddfd39f39fe4
- Date: 2026-12-23
- Snapshot: 6459de92a (see `scope.md`). The source checkout is at 61681cec1; the only difference is this review's own `task.md`.
- Inputs: the 11 boundary files, `architecture.md`, `inventory.md` and `coverage.md`.
- Method: reading and text search. Nothing was built, tested or run for this step.
- All 11 boundary reviews and this synthesis come from the same model. When two of them agree, that is not independent confirmation.

Result: 151 findings came in. One was merged and seven cross-boundary findings were raised, so 157 are open.

Paths are relative to the source checkout. `an/` stands for `source/timewarp-nuru-analyzers/` and `G/` for
`source/timewarp-nuru-analyzers/generators/`. IDs in running text leave out the `RR-` prefix.

## Merged

### RR-surface-03 into RR-hosts-15

`samples/examples.json` has one reader, the frozen MCP server (`source/timewarp-nuru-mcp/tools/get-example-tool.cs:221`).
Deleting the server makes the list dead, so one deletion closes both findings.

RR-hosts-15 is widened and now reads: **Violation. The frozen MCP server is still built and tested, and half of its
example list points at missing files.**

- **Location:** the locations of RR-hosts-15, plus `samples/examples.json`, `source/timewarp-nuru-mcp/tools/get-example-tool.cs:221`
  and `samples/overview.md:7-30`, `:66-80`.
- **Trigger (produced):** ask an installed `timewarp-nuru` MCP server for its examples. 28 of the 58 rows name files that
  do not exist, so the server offers examples it cannot fetch.
- **Impact:** wrong answers to agents, plus the build and test time recorded in RR-hosts-15.
- **Fix:** the deletion in RR-hosts-15, plus `samples/examples.json` and the sections of `samples/overview.md` that describe it.
- **Recurrence:** none needed once the list is gone.

## Compared and kept separate

Two findings merge only when they describe the same defect and one fix closes both.

| Pair | Why they stay separate |
|------|------------------------|
| surface-01, emit-05 | Different code. surface-01 is `RouteTokenOrConfig` (`G/emitters/json-args-emitter.cs:122-172`), which filters the arguments of every app before any scanner runs. emit-05 is the second option scanner, used only with `--json-args`. |
| surface-02, parsing-10 | Same validator and same missing question: can generated code name this method? surface-02 has a produced trigger (local functions). parsing-10 also covers `nameof` and the promised fallback. Fix them in one change. |
| surface-07, ci-tool-14 | Both edit `.agent/local/nuru-specific.md`, on different lines and for different errors. One documentation task can do both. |
| ci-tool-10, devcli-01 | Different code (the ledger, the release job), same remedy: move it into DevCli. |
| repl-11, repl-15 | repl-11 is a wrong result. repl-15 is the duplicate table behind it. |
| parsing-05, extract-11 | parsing-05 is a missing validation. extract-11 is two parallel walks. |
| gen-model-05, parsing-11, emit-09 | Three defects with one root cause, described below. |
| hosts-03, package-05 | Two callers with the same omission. See RR-x-07. |

For the surface-02 and parsing-10 fix: `an/validation/handler-validator.cs:153-213` tests only `IsStatic` and the method's
own accessibility. By reading, a public static method in a private nested class also passes, although generated code
cannot name it. One accessibility check over the method and its containing types covers all of these cases.

## Cross-boundary findings

### RR-x-01

**Violation. Samples, the skill and two readmes teach a main program that exits 0 when a command fails.**

- **Spans:** surface, hosts, core, emit.
- **Location:** `samples/endpoints/05-pipeline/basic/basic.cs:41`; `samples/endpoints/05-pipeline/combined/combined.cs:45`;
  `samples/endpoints/05-pipeline/exception/exception.cs:27`; `samples/endpoints/05-pipeline/filtered-auth/filtered-auth.cs:28`;
  `samples/endpoints/05-pipeline/retry/retry.cs:28`; `samples/endpoints/05-pipeline/telemetry/telemetry.cs:27`;
  `samples/fluent/01-hello-world/fluent-hello-world-lambda.cs:20`; `samples/fluent/03-syntax/fluent-syntax-examples.cs:178`;
  `samples/endpoints/readme.md:36`; `skills/tw-nuru/SKILL.md:391`; `source/timewarp-nuru-devcli/readme.md:441`.
- **Trigger (produced):** run any of these programs with an unknown command, or with a handler that throws. The program
  ends with `await app.RunAsync(args);` and drops the result.
- **Impact:** the failure is only returned, as 1 (`G/emitters/interceptor-emitter.builtin-routes.cs:233-237`,
  `source/timewarp-nuru/invocation/nuru-app.cli-run.cs:244-269`). Nothing sets `Environment.ExitCode` on that path, so a
  script or CI step sees success. The exception and retry samples exist to show failure handling. The search tool copied
  the same line and has the same defect in production (RR-hosts-02, cause 1).
- **Size:** the search found 51 sample programs that return the result, and 59 returns and no discards in the other org
  repositories. Four old posts under `documentation/posts/` also discard it; they are history and can stay.
- **Fix:** `return await app.RunAsync(args);` in the eleven places. Setting `Environment.ExitCode` in core is not
  proposed: it would leak from one app to the next in a process that runs several, as the tests do.
- **Recurrence:** the analyzer rule proposed in RR-hosts-02, which reports a discarded `RunAsync` result in top-level
  statements. Samples treat warnings as errors, so it covers them too.

### RR-x-02

**Violation. Shell completion completes the last word on the line, not the word at the cursor.**

- **Spans:** emit, repl. The lead came from the `repl` review.
- **Location:** `G/emitters/completion-emitter.cs:80-85`, `:134`;
  `source/timewarp-nuru/completion/completion/templates/pwsh-completion-dynamic.ps1:8-12`.
- **Trigger (produced):** in bash or zsh, type a full command, move the cursor back to an earlier word and press Tab.
  Ganda is one app that uses shell completion.
- **Impact:** the emitted code takes the current word from `args[^1]` and the prefix from `args[..^1]`, so it offers
  values for the wrong word. `TryGetParameterInfo` in the same file (`:225-229`, `:245`) does use `cursorIndex`, so the
  two methods disagree about which word is being completed.
- **Evidence:** by reading only; not run. The bash template sends all words with `$cword`
  (`source/timewarp-nuru/completion/completion/templates/bash-completion-dynamic.sh:23`) and zsh sends all words with
  the cursor position (`zsh-completion-dynamic.zsh:15`). PowerShell always reports the last position. Fish sends only
  the words up to the cursor, and the REPL cuts the text at the cursor
  (`source/timewarp-nuru/repl/input/tab-completion-handler.cs:85`), so neither is affected.
- **Fix:** cut the word list at the cursor once, at the start of the emitted method. That corrects bash and zsh. Then
  report the real cursor position from the PowerShell template. The single provider in RR-repl-14 is the wider fix.
- **Recurrence:** a completion test with the cursor on a middle word.

### RR-x-03

**Violation, constructed. A `[NuruRoute]` class on plain `IRequest<T>` runs, and its result is thrown away.**

- **Spans:** extract, gen-model.
- **Location:** `G/extractors/endpoint-extractor.handler.cs:116-137`;
  `G/extractors/operation-endpoint-extractor.mediator.cs:50-71`.
- **Trigger (constructed):** an endpoint class that implements `IRequest<string>` instead of `IQuery<string>` or
  `ICommand<string>`. The `gen-model` reviewer checked it: the handler returns "RESULT", the app prints nothing, exits 0
  and gives no diagnostic.
- **Impact:** a valid mediator request compiles and loses its output without a message.
- **Counter-evidence checked:** two org repositories have `[Operation]` contracts on bare `IRequest<T>`
  (`invoke-metered-capability-contracts.cs:30` in timewarp-architecture, `submit-tip-contracts.cs:29` in
  timewarp-dev-tools-app). The Design region of `operation-endpoint-extractor.cs:10` says such a type is not an
  endpoint, so skipping those is intended. No org `[NuruRoute]` class has this form, so the trigger stays constructed.
- **Fix:** one method that reads the response type from `IRequest<T>`, used by both extractors. In the mediator source
  the command and query interfaces all derive from it. This also removes that duplicate from RR-extract-12. Keep the
  rule that an `[Operation]` type with no mediator kind is not an endpoint.
- **Recurrence:** a generator test for this form.

### RR-x-04

**Violation, constructed. NURU055 sends the author to a mode with the same failure, where nothing reports it.**

- **Spans:** parsing, emit.
- **Location:** `an/diagnostics/diagnostic-descriptors.service.cs:61-68`; `an/validation/service-validator.cs:35`.
- **Trigger (constructed):** two services that take each other in their constructors. NURU055 says "or use
  .UseMicrosoftDependencyInjection()", and its description says that mode "handles cycles via lazy resolution".
- **Impact:** the author follows the advice, the validator returns early for that mode, and the build is clean. The
  Microsoft container rejects a constructor cycle when the service is resolved, so the app fails at run time. That
  behavior is known from the library and was not run here.
- **Fix:** remove the advice from both texts. Run the cycle check in runtime DI mode too, for the registrations the
  generator can see.
- **Recurrence:** a two-service cycle test in both modes. None exists today, although two files suggest it.
  `Should_resolve_circular_dependency_with_runtime_di`
  (`tests/timewarp-nuru-tests/generator/generator-26-constructor-dependency-resolution.cs:350`) registers two services
  whose constructors take nothing (`:29`, `:56`), so it passes without a cycle. `generator-26b-constructor-dependency-graphs.cs:10`
  describes a cycle test, but the file only declares two interfaces for it (`:126-134`) and never uses them.
  Give the first a real cycle, and delete the unused interfaces and that sentence from the second file. Related: RR-emit-07.

### RR-x-05

**Opportunity. Tests read and write the developer's real REPL history.**

- **Spans:** repl, surface.
- **Location:** `source/timewarp-nuru/repl/repl-history.cs:181-199`; 46 test files under `tests/`.
- **Trigger (produced):** run the test suite. History is on by default and is stored under `~/.nuru/history/<app>`. 46
  test files that name `AddRepl` or `ReplOptions` set neither `PersistHistory = false` nor `HistoryFilePath`.
- **Impact:** on this machine 38 of the 39 files in that folder have test names. A test session also loads what earlier
  runs left there, so its start state depends on the machine. No wrong test result was found.
- **Intent:** `tests/timewarp-nuru-tests/repl/repl-40-reader-state-desync.cs:16-17` turns persistence off for this reason.
- **Fix:** one shared test default that turns persistence off or uses a temporary folder.
- **Recurrence:** a check at the end of the suite that the folder did not change.

### RR-x-06

**Opportunity. The words of a command are worked out again in each place that needs them.**

- **Spans:** gen-model, emit, parsing, hosts.
- **Location:** `G/models/route-definition.cs:110`, `:197`, `:218`; `G/emitters/json-args-emitter.helpers.cs:197`;
  `G/emitters/interceptor-emitter.method-body.cs:136`, `:348`; `G/emitters/route-help-emitter.cs:145`;
  `G/emitters/route-matcher-emitter.cs:108`, `:179`, `:193`; `G/nuru-generator.model.cs:205`;
  `source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:82-100`.
- **Problem:** `RouteDefinition.Literals` joins the group prefix and the literals but leaves out aliases, so other code
  splits `GroupPrefix` again. The answers then differ:
  - the score leaves out the group words (gen-model-01)
  - the overlap check leaves out aliases (parsing-09)
  - prefix removal is written twice (emit-10)
  - the alias matcher is a copy (emit-11)
  - the MCP tool name is built from the pattern text (hosts-16)
  - completion words are not filtered (emit-01)
- **New, by reading:** an alias runs at the score of its main pattern. Routes are sorted once by `ComputedSpecificity`,
  and the aliases are emitted inside that route's step. An alias with more literal words can therefore still lose to a
  more general route.
- **Fix:** one list of literal forms on `RouteDefinition`: the main form and each alias, as arrays of words, each with
  its own score. The matcher, scorer, overlap check, help, completion and the tool catalog all read it. The listed
  findings stay open, because each has a small fix that does not need this one.
- **Recurrence:** the single owner. A table test can compare help, completion, capabilities and routing for one grouped
  route with an alias.

### RR-x-07

**Opportunity. Each caller handles a missing program by hand, and two forgot.**

- **Spans:** hosts, package, devcli, ci-tool, emit.
- **Location:** 16 catches of `Win32Exception` in 11 files: seven under `source/timewarp-nuru-devcli/content/any/`, eight
  under `tools/dev-cli/`, and one emitted by `G/emitters/capabilities-emitter.cs`. The two without one are
  `source/timewarp-nuru-search/services/capabilities-client.cs:30` (RR-hosts-03) and `runfiles/aot-benchmark.cs:158`
  (RR-package-05).
- **Problem:** Amuru throws `Win32Exception` when the program does not exist. `WithNoValidation()` covers only the exit
  code, so its name suggests more safety than it gives.
- **Fix:** a "not found" result in TimeWarp.Amuru, then delete the catches. Amuru is a sibling repository, so this is a
  task there. RR-hosts-03 and RR-package-05 keep their own small fixes and do not wait for it.
- **Recurrence:** the result type, which a caller cannot ignore as easily as an exception it does not know about.

## Root causes

These groups get no new IDs. They show where one change closes several findings.

| Root cause | Findings | One change |
|------------|----------|------------|
| Public builder methods and the interpreter are not checked against each other | core-02, gen-model-02, extract-04, extract-05, gen-model-09, core-08 | A reflection test: every public builder member is interpreted or reports a diagnostic |
| "What can DI supply" is decided in several places | emit-09, parsing-11, gen-model-05, emit-03 | The single resolver with a closed result from emit-09, also used by the validator |
| No owner for per-app state and its disposal | emit-02, emit-03, emit-08, emit-13, core-03, core-04 | A decision first: do session and command lifetimes stay? The core review found no org repository that uses them |
| Generated code that does not compile, with the error shown in generated code | emit-06, extract-02, extract-03, extract-09, gen-model-02, gen-model-05, parsing-06, parsing-10, surface-02, package-06 | A table test that compiles the output for each input form |
| Code is still emitted after Nuru reports an error | emit-07, parsing-10, surface-02 | Stop emitting for an app that has a Nuru error |
| Warnings switched off that would have shown a finding | package-09, package-02, parsing-10 | Remove the suppressions and fix what appears |
| REPL reader state reset by hand | repl-01, repl-02, repl-07, repl-10 | One state object with one reset |
| Key bindings kept in more than one table | repl-03, repl-04, repl-11, repl-15 | One table |
| Pipeline code copied between repositories | devcli-01, ci-tool-10, ci-tool-12 | Ship it in DevCli |
| Freshness checks that look at the wrong file | hosts-01, hosts-14, devcli-05 | No shared fix. Each needs the full set of inputs |
| Leftovers from before the generator | core-02, core-07, core-10, parsing-12, parsing-13, parsing-15, gen-model-07, gen-model-08, extract-13, emit-11, package-11, repl-17 | Deletion, in the order below |
| Documentation drift | parsing-16, repl-19, devcli-16, ci-tool-14, surface-05, surface-06, surface-07, surface-08, surface-09 | One or two documentation tasks |

On emission after an error: `CreateGeneratorModelWithValidation` always returns the model, and `nuru-generator.cs` emits
whenever the model is not null, whatever was reported. No Design region explains this. The fix of RR-emit-07 should cover it.

## Fixes that conflict or depend on each other

| Findings | Resolution |
|----------|------------|
| hosts-16, parsing-12 | hosts-16 proposes `PatternParser` at run time, and parsing-12 removes it from the runtime. Let the generator write the literal words into the catalog instead (RR-x-06). |
| surface-01, gen-model-03 | The small fix filters arguments only when the app has configuration, so it depends on `HasConfiguration` being right. Fix gen-model-03 with it or before it. In 16 emitted org files (Nuru's dev CLI and 15 in ganda) none has a configuration list, so the small fix is enough for those. Apps with configuration still need the narrower rule. |
| hosts-02, emit-12 | Land them together. Today a failed search prints its error as a result and returns 0. Once it returns 1, the emitted search command says the search tool must be installed for every failure, and drops stderr. |
| hosts-09, hosts-12 | hosts-09 first. Its closed result is what the shared "run one call" method should return. |
| emit-01, repl-14 | emit-01 first, then merge the two completion providers. |
| repl-08, package-12, core-01 | If the clipboard code goes, `TimeWarp.Nuru` can drop Amuru. The replacement that core-01 names for its members is then not available to consumers without Amuru. No org repository calls those members. |
| core-07, core-02, hosts-15, parsing-12, parsing-13, package-10, surface-11 | Do them in this order. Each deletion shrinks the next one, and the standalone test list shrinks at the end. |
| package-07, package-08, ci-tool-08, devcli-14 | package-07 first. The package set and the layout list then shrink. |
| ci-tool-01, ci-tool-09, ci-tool-10 | Fix and trim the ledger before sharing it. |
| core-04, emit-08 | Decide on the lifetimes (core-04) before repairing the emitted scope. |

## Open questions settled or left open

- **Endpoints on bare `IRequest<T>`:** the `gen-model` statement that no org endpoint has this form holds for `[NuruRoute]`. See RR-x-03.
- **`architecture.md` question C6:** answered by package-11. The wording is out of date.
- **`architecture.md` edge E45:** covered by package-12.
- **`architecture.md` edges E43 and E44** (may the generator name types from optional packages): still an evidence gap. The
  builder stubs live in the optional packages, so the types exist whenever the call compiles. A version mismatch between
  the packages was not examined.
- **`architecture.md` constraint C10** (idle default kept twice): holds today. It stays a proposed check and is not a finding.

## Ranking

Order inside each group is by impact on org repositories, then by size of the change. It is a judgment, not a measurement.

### A. Violations with a produced trigger (47)

1. RR-surface-01
2. RR-repl-03
3. RR-repl-02
4. RR-devcli-03
5. RR-devcli-01
6. RR-hosts-02
7. RR-x-01
8. RR-repl-05
9. RR-hosts-01
10. RR-emit-03
11. RR-emit-02
12. RR-repl-01
13. RR-repl-06
14. RR-ci-tool-01
15. RR-package-02
16. RR-package-01
17. RR-emit-01
18. RR-hosts-08
19. RR-hosts-05
20. RR-hosts-03
21. RR-hosts-06
22. RR-devcli-06
23. RR-devcli-05
24. RR-devcli-08
25. RR-devcli-07
26. RR-devcli-02
27. RR-ci-tool-06
28. RR-repl-04
29. RR-repl-08
30. RR-repl-07
31. RR-repl-09
32. RR-x-02
33. RR-parsing-03
34. RR-surface-02
35. RR-parsing-01
36. RR-parsing-02
37. RR-emit-04
38. RR-package-03
39. RR-devcli-04
40. RR-ci-tool-02
41. RR-ci-tool-04
42. RR-ci-tool-03
43. RR-ci-tool-05
44. RR-hosts-04
45. RR-package-05
46. RR-package-04
47. RR-hosts-15

### B. Violations with a constructed trigger (48)

48. RR-ci-tool-07
49. RR-gen-model-01
50. RR-extract-05
51. RR-surface-04
52. RR-core-03
53. RR-core-05
54. RR-x-03
55. RR-parsing-05
56. RR-parsing-04
57. RR-parsing-09
58. RR-gen-model-03
59. RR-extract-03
60. RR-package-06
61. RR-extract-01
62. RR-extract-08
63. RR-emit-07
64. RR-x-04
65. RR-parsing-11
66. RR-gen-model-02
67. RR-gen-model-05
68. RR-extract-02
69. RR-extract-09
70. RR-emit-06
71. RR-parsing-06
72. RR-parsing-10
73. RR-parsing-07
74. RR-parsing-08
75. RR-extract-04
76. RR-extract-06
77. RR-extract-10
78. RR-emit-05
79. RR-core-04
80. RR-emit-08
81. RR-hosts-07
82. RR-hosts-16
83. RR-core-02
84. RR-core-01
85. RR-core-06
86. RR-gen-model-04
87. RR-repl-10
88. RR-repl-12
89. RR-repl-13
90. RR-repl-11
91. RR-devcli-10
92. RR-devcli-09
93. RR-devcli-12
94. RR-devcli-11
95. RR-extract-07

### C. Opportunities (62)

96. RR-emit-09
97. RR-x-06
98. RR-parsing-12
99. RR-package-09
100. RR-emit-10
101. RR-hosts-09
102. RR-hosts-12
103. RR-hosts-11
104. RR-ci-tool-08
105. RR-ci-tool-10
106. RR-devcli-15
107. RR-core-07
108. RR-parsing-13
109. RR-gen-model-08
110. RR-gen-model-07
111. RR-ci-tool-09
112. RR-surface-12
113. RR-extract-11
114. RR-repl-15
115. RR-repl-14
116. RR-gen-model-09
117. RR-core-08
118. RR-extract-13
119. RR-extract-12
120. RR-emit-11
121. RR-emit-12
122. RR-parsing-15
123. RR-repl-17
124. RR-ci-tool-13
125. RR-package-10
126. RR-package-08
127. RR-package-07
128. RR-x-07
129. RR-hosts-14
130. RR-hosts-13
131. RR-hosts-10
132. RR-repl-16
133. RR-repl-18
134. RR-gen-model-10
135. RR-gen-model-06
136. RR-parsing-14
137. RR-surface-10
138. RR-surface-11
139. RR-ci-tool-11
140. RR-ci-tool-12
141. RR-x-05
142. RR-devcli-13
143. RR-devcli-14
144. RR-package-11
145. RR-package-12
146. RR-emit-13
147. RR-core-09
148. RR-surface-05
149. RR-surface-06
150. RR-surface-09
151. RR-surface-08
152. RR-surface-07
153. RR-core-10
154. RR-parsing-16
155. RR-repl-19
156. RR-devcli-16
157. RR-ci-tool-14

## Notes for the challenger

- Session b6fb1e28 raised RR-x-01 to RR-x-07 and widened RR-hosts-15, so it cannot challenge those eight.
- Claims here that rest on reading alone: RR-x-02 (the whole finding), the alias score in RR-x-06, the private nested class
  under surface-02 and parsing-10, and the container's reaction to a cycle in RR-x-04.
- Counts here come from text searches: 51 returns, 59 org returns, 46 test files, 16 catches. A different search pattern may give
  slightly different numbers. The findings do not depend on the exact values.
- Coverage is unchanged by this step. The files read here were read to check findings, not to review an area.

Status: complete
