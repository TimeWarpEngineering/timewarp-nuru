# Disposition

- Written by: claude-opus-5-6 / 18cde71e-24d3-4b2b-ad6e-ccf9cb4da12f. This session wrote every row.
- Date: 2026-12-26
- Source checkout: 1bd08a7dd, identity in `drift-1.md`
- Scope: the 146 findings that `disposition-drift-1.md` does not name. That file stays in force for its 11.
- This session neither raised, revised nor challenged any of the 146. It is the same model as the raiser.

| Verdict | Count | Findings |
|---------|-------|----------|
| Accept | 116 | the tables below |
| Revise | 29 | the sections under "Revised" |
| Escalate | 1 | RR-devcli-01 |
| Reject | 0 | |

By kind: 85 Violations and 61 Opportunities. The kind changed for 6 of them: RR-ci-tool-02, RR-devcli-03, RR-devcli-04, RR-devcli-11, RR-repl-08, RR-repl-09.

**Challenges.** `C1` is `challenge/round-1/grok-01a2a327-6b15-7203-bea8-fdb789056208.md` and `C2` is
`challenge/round-1/grok-01a2a33e-d9b0-7f83-b09f-f556a431647e.md`. Each has a section per ID. Both come from grok-4.7, a different model from the raiser.
Round 2 is the file `challenge/drift-1/rr-<id>.md`, also by grok-4.7. For the corrections of round 1 it is therefore `same model, fresh context`.

**Text in force.** Accept: the boundary file, or `synthesis.md` for an `RR-x` ID. Revise: the section below. Escalate: none yet.

**How far the corrections were checked.** Round 2 confirmed 3 corrections of round 1 as they stood: RR-repl-08, RR-repl-09, RR-repl-13. It changed the other 26 again, and by the round
cap nobody challenges that last wording. Count those 26 as "correction not confirmed", and let their tasks start by confirming it.

**What this session read.** For the eight findings whose code changed after their only challenge: the current code. For the rest: the challenge
text, and the code only where a row says "checked here" or "read here". Paths are shortened as in `findings.md`.

## Accepted as written (116)

The fix and the recurrence rule are those of the text in force. A sentence that starts with "Fix" picks one of the choices or narrows it.

### emit

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-emit-01 | Violation | C1 Uphold | Accept | `interceptor-emitter.scaffold.cs:193` and `:199` pass every endpoint beside the filtered model. Help and capabilities use the filtered routes only. |
| RR-emit-02 | Violation | C1 Uphold | Accept | `interceptor-emitter.scopes-and-runtime-di.cs:193-203` returns early once the static provider is set, and nothing clears it for the next app. |
| RR-emit-03 | Violation | C1 Uphold | Accept | `behavior-emitter.cs:310-312` resolves with command scope for a behavior that lives as long as the process. |
| RR-emit-04 | Violation | C2 Uphold | Accept | `route-matcher-emitter.alias-match.cs:61` builds a label from `string.GetHashCode`, which differs per process. Fix: the index of the alias. |
| RR-emit-05 | Violation | C2 Uphold | Accept | `json-args-emitter.attempt.cs:229-276` takes one value where `route-matcher-emitter.option-parsing.cs:167-254` takes a run of values. |
| RR-emit-06 | Violation | C2 Uphold | Accept | The challenger followed the nullable `char` case: `route-matcher-emitter.option-conversions.cs:52-54` assigns a variable that is never declared. |
| RR-emit-07 | Violation | C2 Uphold | Accept | `service-scope-expressions.cs:65-75` has no visited set, and an app with NURU055 is still emitted. Fix: do not emit an app with a cycle. |
| RR-emit-08 | Violation | C2 Uphold | Accept | `interceptor-emitter.scopes-and-runtime-di.cs:62-73` has no `try`, so one throw skips the other items and the reset. RR-core-04 comes first. |
| RR-emit-09 | Opportunity | C2 Uphold | Accept | Four resolvers confirmed. `service-resolver-emitter.cs:331` looks for a failure text that the constructor path does not write. |
| RR-emit-10 | Opportunity | C2 Uphold | Accept | The two copies make the same decision (`nuru-generator.model.cs:205`, `interceptor-emitter.method-body.cs:348`). Fix: filter once, when the model is built. |
| RR-emit-12 | Opportunity | C2 Uphold | Accept | `capabilities-emitter.cs:90` and `:97` print the same "not installed" text for a missing tool and for a failed run. Land with RR-hosts-02. |
| RR-emit-13 | Opportunity | C2 Uphold | Accept | Evidence gap confirmed. `interceptor-emitter.services.cs:317-319` sets the old singletons to null, and no source says who disposes them. |

### extract

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-extract-01 | Violation | C2 Uphold | Accept | `app-extractor.cs:275-288` asks one semantic model about nodes from other files, which throws. Fix: use the model of the node's own tree. |
| RR-extract-02 | Violation | C2 Uphold | Accept | `extension-method-lowerer.registration.cs:175-182` and `:203-209` look a short name up in the global namespace only. A fully written name works. |
| RR-extract-03 | Violation | C2 Uphold | Accept | `service-extractor.cs:270-281` knows factories only as lambdas, so an instance is stored as a type and built with `new`. |
| RR-extract-04 | Violation | C2 Uphold | Accept | `dsl-interpreter.expressions.cs:201` dispatches by name without the check that its own Design region requires. |
| RR-extract-05 | Violation | C2 Uphold | Accept | Confirmed per case, for example `dsl-interpreter.arguments.cs:58-64`. With runtime DI the copied lambda still runs, so the loss is in the source-generated path. |
| RR-extract-06 | Violation | C2 Uphold | Accept | `route-definition-builder.cs:167-174` drops the default value when it rebinds the handler parameters. |
| RR-extract-07 | Violation | C2 Uphold | Accept | `route-definition-builder.cs:185-202` pairs a shortened list by index, so the message names the wrong parameter. |
| RR-extract-09 | Violation | C2 Uphold | Accept | `dsl-interpreter.app-config.cs:223-276` copies raw text. Top-level usings are copied too, so only aliases, nested usings and local names break. |
| RR-extract-10 | Violation | C2 Uphold | Accept | `referenced-method-decompiler.cs:91`, `:145` and `:162` use a method number from the reference assembly in the `lib/` assembly and never compare the name. |
| RR-extract-11 | Opportunity | C2 Uphold | Accept | Comments in `endpoint-extractor.properties.cs:16-17` and `operation-endpoint-extractor.bindings.cs:6` ask the reader to keep two walks in step. |
| RR-extract-12 | Opportunity | C2 Uphold | Accept | `handler-extractor.method-symbols.cs:39` does not quote a string default. The other two formatters do. RR-x-03 removes one of the duplicates. |

### core

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-core-01 | Violation | C2 Uphold | Accept | `path-extensions.cs:21-27` calls its own `[CallerFilePath]` helper, so the path is that of a Nuru source file. |
| RR-core-02 | Violation | C2 Uphold | Accept | No caller, or a throw, for all three. Fix: delete them. RR-core-07 already deletes the builder type behind the `Map` overload. |
| RR-core-03 | Violation | C2 Uphold | Accept | `nuru-call-context.cs:66` is one bool without an app, so a nested call into another app skips the gate of that app. |
| RR-core-04 | Violation | C2 Uphold | Accept | The container tracks an instance returned by a transient factory each time (`nuru-service-collection-extensions.cs:91-99`). Fix depends on an open decision, below. |
| RR-core-05 | Violation | C2 Uphold | Accept | `enum-type-converter.cs:39-56` accepts a comma list for an enum without `[Flags]`, against its Design region. |
| RR-core-06 | Violation | C2 Uphold | Accept | `safe-exception-converter.cs:18` does not override `CanConvert`, so the registered derived types use the ordinary path. |
| RR-core-08 | Opportunity | C2 Uphold | Accept | `NuruAppBuilder` has an internal constructor, no subclass and virtual methods. The non-generic `EndpointBuilder` is never built. |
| RR-core-09 | Opportunity | C2 Uphold | Accept | **Code read again.** `telemetry-behavior.cs:60` still counts a command only after `proceed()` returns, and a failure counts at `:72` only. No source says which was meant. |

### hosts

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-hosts-01 | Violation | C1 Uphold | Accept | `nuru-daemon-paths.cs:182-185` uses the write time of the entry file only. The Design region promises a new socket for a rebuilt app. |
| RR-hosts-02 | Violation | C1 Uphold | Accept | `program.cs:22` drops the result of `RunAsync`, and the handlers print errors without setting an exit code. |
| RR-hosts-03 | Violation | C1 Uphold | Accept | `capabilities-client.cs:30-34` has no catch for a missing program, against its Design region. The fix does not wait for RR-x-07. |
| RR-hosts-04 | Violation | C2 Uphold | Accept | `search-index.cs:297` parses without `RoundtripKind`, so local time is printed with the label UTC. |
| RR-hosts-05 | Violation | C1 Uphold | Accept | `nuru-daemon-server.session.cs:62-66` reads the call count and then cancels, as two steps. A new call can arrive between them. |
| RR-hosts-06 | Violation | C1 Uphold | Accept | `search-index.cs:313-319` runs two deletes with no transaction. The other writers in the file use one. |
| RR-hosts-07 | Violation | C2 Uphold | Accept | `nuru-daemon-server.session.cs:28-34` catches cancellation only, and `nuru-daemon-protocol.cs:138-140` throws on a number in the argument list. |
| RR-hosts-09 | Opportunity | C2 Uphold | Accept | Five different causes return the same code 1 (`nuru-daemon-client.cs:53`, `:60`, `:70`, `:81`, `:92`). Do this before RR-hosts-12. |
| RR-hosts-10 | Opportunity | C2 Uphold | Accept | `nuru-daemon-launcher.cs:80-97` redirects the error stream and never reads it. |
| RR-hosts-11 | Opportunity | C2 Uphold | Accept | `nuru-mcp-tool-catalog.cs:47-54` can filter by group only, and `LocalOnly` is read when a call is forwarded, not when tools are listed. |
| RR-hosts-12 | Opportunity | C2 Uphold | Accept | Both hosts have a `ConsoleRedirect`, and the two already differ: only the MCP copy has `RedirectOutToError`. |
| RR-hosts-13 | Opportunity | C2 Uphold | Accept | `capabilities_json` is never selected. `endpoint_json` is read, but its content is never printed (`search-index.query.cs:103-138`). Fix: stop storing them. |
| RR-hosts-14 | Opportunity | C2 Uphold | Accept | `search-query.cs:91-98` returns as soon as any row exists, so a newer program keeps its old rows. |
| RR-hosts-16 | Violation | C2 Uphold | Accept | `nuru-mcp-tool-catalog.cs:82-100` splits the original pattern text, including descriptions. Take the literal words from the generator, not from `PatternParser` (`synthesis.md`). |

### parsing

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-parsing-02 | Violation | C2 Uphold | Accept | `ParseOption` keeps only the description before the value, and both readers use only that one (`compiler.cs:163-169`, `pattern-string-extractor.cs:107-113`). |
| RR-parsing-03 | Violation | C2 Uphold | Accept | `parser.segments.cs:235` stores `{env}`, and `parse-error.cs:28` adds a second pair of braces. Fix: store the bare name. |
| RR-parsing-04 | Violation | C2 Uphold | Accept | `semantic-validator.cs:111-140` forgets the optional value at a literal, and the matcher then reads past the end of the array. |
| RR-parsing-05 | Violation | C2 Uphold | Accept | `SemanticValidator` runs only from the pattern parser, and `model-validator.cs:28-48` has no copy of rules S001 to S006. |
| RR-parsing-06 | Violation | C2 Uphold | Accept | `semantic-validator.cs:68-109` compares names as written. `--dry-run` and `--dryRun` both become `DryRun`. |
| RR-parsing-07 | Violation | C2 Uphold | Accept | The matcher rejects an unknown option (`route-matcher-emitter.unknown-options.cs:36-42`), so the second route in the example does run. |
| RR-parsing-08 | Violation | C2 Uphold | Accept | `overlap-validator.cs:209-228` treats two missing short forms as equal. |
| RR-parsing-09 | Violation | C2 Uphold | Accept | `overlap-validator.cs:32-133` never reads the aliases. |
| RR-parsing-11 | Violation | C2 Uphold | Accept | `service-validator.cs:244-251` skips every options type for a service constructor, and `framework-services.cs:119-120` then emits `default!`. |
| RR-parsing-14 | Opportunity | C2 Uphold | Accept | Two lists confirmed. The one in the message lacks, for example, `int32` and `datetimeoffset` (`type-conversion-map.cs:102-136`). |
| RR-parsing-15 | Opportunity | C2 Uphold | Accept | No use found for the named members. The count of 32 unused log messages out of 38 was not repeated. |
| RR-parsing-16 | Opportunity | C2 Uphold | Accept | Each cited sentence was compared with the code and is wrong. The fix belongs in the documents. |

### package

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-package-01 | Violation | C1 Uphold | Accept | `TimeWarp.Nuru.Build.targets:25-28` has no inputs or outputs, and `GenerateNuruJsonContextTask.cs:149` always writes. A project without JSON types does not pay. |
| RR-package-02 | Violation | C1 Uphold | Accept | `handler-invoker-emitter.output.cs:114` and `:121` call the overload that takes options. `Directory.Build.props:67-68` hides the warnings. |
| RR-package-05 | Violation | C2 Uphold | Accept | `aot-benchmark.cs:158-167` has no catch for a missing program, and `:252-258` reads a committed old result file. |
| RR-package-06 | Violation | C2 Uphold | Accept | `GenerateNuruJsonContextTask.cs:76` passes no project constants, and the empty catch at `GenerateNuruJsonContextTask.Extraction.cs:80-84` breaks the Design rule to fail loudly. |
| RR-package-07 | Opportunity | C2 Uphold | Accept | No project in this repository references the package, and `timewarp-nuru.csproj:118` ships the same DLL. The failed build was not repeated. |
| RR-package-10 | Opportunity | C2 Uphold | Accept | The generated grants compile into shipped libraries. Three of the six target folders of the generator script do not exist. The count of 374 was not repeated. |

### repl

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-repl-01 | Violation | C1 Uphold | Accept | `repl-console-reader.cs:303-304` and `:330` use a saved row and have no term for the scrolled line. |
| RR-repl-02 | Violation | C1 Uphold | Accept | `repl-console-reader.kill-ring.cs:208-210` slices with an old span and no bounds check. The session catches a different exception type. |
| RR-repl-05 | Violation | C1 Uphold | Accept | `repl-history.cs:80-83` clears memory only, and `Save` (`:141-160`) reads the file back in. Fix: delete the file in `Clear`, or keep a cleared flag that `Save` honors. |
| RR-repl-06 | Violation | C1 Uphold | Accept | `Save` runs only from `Dispose`, and `repl-history.cs:222-229` truncates the real file before it writes. |
| RR-repl-07 | Violation | C2 Uphold | Accept | `repl-session.cs:229-235` builds a new reader for each prompt, and the kill ring and insert mode are fields of the reader. |
| RR-repl-10 | Violation | C2 Uphold | Accept | `repl-console-reader.multiline.cs:62-108` mixes the new line index with the old top row. `repl-history.cs:239-242` splits an entry at each line break. |
| RR-repl-11 | Violation | C2 Uphold | Accept | `key-binding-catalog.cs:107-112` throws for any name outside the four built-in profiles. |
| RR-repl-12 | Violation | C2 Uphold | Accept | Bash and PowerShell insert the raw value (`bash-completion-dynamic.sh:38-47`, `pwsh-completion-dynamic.ps1:39-45`). The zsh and fish templates were not read again. |
| RR-repl-14 | Opportunity | C2 Uphold | Accept | `irepl-route-provider.cs:13-17` has no access to the source registry that the shell path asks first. Do RR-emit-01 before it. |
| RR-repl-15 | Opportunity | C2 Uphold | Accept | The profiles and `key-binding-catalog.assignments.cs` name the same chords. One table also serves RR-repl-11 and RR-repl-19. |
| RR-repl-16 | Opportunity | C2 Uphold | Accept | `repl-console-reader.cs:214-268` redraws for each character. The timings in the boundary file were measured once and are a hypothesis. |
| RR-repl-18 | Opportunity | C2 Uphold | Accept | `repl-options.cs:72` says the interface is in another layer, but both types are in the same project. Fix: type the property. |

### devcli

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-devcli-02 | Violation | C1 Uphold | Accept | `dev-doctor-dotnet-checks.cs:77-81` fails a file without `sdk.version` before the SDK is asked. One Design region holds both rules; `:16-17` is the one to delete. |
| RR-devcli-05 | Violation | C1 Uphold | Accept | `dev-doctor-dev-binary-check.cs:51-62` looks only under `tools/dev-cli`. Fix: also compare the package pin, `Directory.Build.props` and `global.json`. |
| RR-devcli-06 | Violation | C1 Uphold | Accept | `pull-request-build-classifier.cs:319-341` skips `.github/actions/`, which nuru's own workflow uses. |
| RR-devcli-07 | Violation | C1 Uphold | Accept | `attestation-verify-runner.cs:64-65` recognizes one kind of fetch failure and loses the others. |
| RR-devcli-08 | Violation | C1 Uphold | Accept | **Code read again.** The tag is still deleted only after a failed push (`release-command.guards.cs:267-288`), and `release-guard.cs:171-189` still gives one advice for every case. Only comments and other methods changed. |
| RR-devcli-09 | Violation | C2 Uphold | Accept | **Code read again.** `release-command.cs:159-165` still passes only the output to the guard. The lines moved by three. |
| RR-devcli-10 | Violation | C2 Uphold | Accept | `prerelease-distance.cs:72-95` prints "behind", and `check-version-command.cs:216-241` then prints "safe to release" with exit code 0. |
| RR-devcli-12 | Violation | C2 Uphold | Accept | `benchmark-base-checkout.cs:47-76` cleans up after a failed git command but not after a cancel. |
| RR-devcli-13 | Opportunity | C2 Uphold | Accept | No production caller. The challenger adds that the runner does not catch a throwing `HasPass` or `RecordPass`, although its Design region says a throwing cache counts as no key. Fix that text or the code in the same task. |
| RR-devcli-14 | Opportunity | C2 Uphold | Accept | **Code read again.** All three parts hold; see the note below. |
| RR-devcli-15 | Opportunity | C2 Uphold | Accept | **Code read again.** Both commands still loop over the lookups (`check-version-command.cs:171`, `release-command.guards.cs:140`). See the note below. |
| RR-devcli-16 | Opportunity | C2 Uphold | Accept | The option is `--attestation`. `dev-cli-config-locator.cs:10` and `dev-config.md:10` say `--attestation-mode`. The 401 sentence at `dev-doctor.md:73` goes too. |

### gen-model

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-gen-model-01 | Violation | C2 Uphold | Accept | `ir-route-builder.cs:51-52` scores the segments only, so `admin status` (1000) loses to `admin {name}` (1100). |
| RR-gen-model-02 | Violation | C2 Uphold | Accept | `dsl-interpreter.app-config.cs:208-218` keeps only the first parameter. Fix: delete the overload, or carry both. |
| RR-gen-model-03 | Violation | C2 Uphold | Accept | `add-configuration-locator.cs:40-53` searches syntax, and a referenced library has none. Do this before or with RR-surface-01. |
| RR-gen-model-04 | Violation | C2 Uphold | Accept | `built-in-flags.cs:30-36` reserves `-s` and `--search`, but no built-in route handles either one alone. |
| RR-gen-model-05 | Violation | C2 Uphold | Accept | `framework-services.cs:40-47` compares with `StartsWith`, so `IConfigurationSection` counts as `IConfiguration`. Fix: compare the full name. |
| RR-gen-model-06 | Opportunity | C2 Uphold | Accept | `run-async-locator.cs:20` knows `RunAsync` only. `nuru-app.cs:212` throws at run time for the other method. |
| RR-gen-model-07 | Opportunity | C2 Uphold | Accept | Only five locators have a caller. The challenger checked the five live ones and a sample of the others, not all 22. |
| RR-gen-model-09 | Opportunity | C2 Uphold | Accept | `IrAppBuilder<TSelf>` has one closed form, and the interfaces only forward to it. |
| RR-gen-model-10 | Opportunity | C2 Uphold | Accept | `route-definition.cs:36` stores text, and `capabilities-emitter.cs:419-426` maps any unknown text to "Unspecified". |

### ci-tool

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-ci-tool-01 | Violation | C1 Uphold | Accept | `green-key-ledger.cs:381-385` answers `full` for an empty candidate list. `green-key-skip.cs:6-9` says such a push packs only. |
| RR-ci-tool-03 | Violation | C2 Uphold | Accept | `build-command.cs:70-73` cleans without a configuration, which means Debug, and `:100-104` builds Release. |
| RR-ci-tool-04 | Violation | C2 Uphold | Accept | **Code read again.** The method and what its callers do with it are unchanged; see the note below. |
| RR-ci-tool-05 | Violation | C2 Uphold | Accept | `analyze-command.cs:72-96` runs a local tool, and nothing in the repository restores local tools. |
| RR-ci-tool-06 | Violation | C2 Uphold | Accept | `workflow.yml:488-514` throws on one failed API call. The next cleanup step has `continue-on-error`; this one does not. |
| RR-ci-tool-07 | Violation | C2 Uphold | Accept | `green-key-markers.cs:78-112` never reads the repository id. The rule that forks stage no marker is code that the fork runs itself. |
| RR-ci-tool-10 | Opportunity | C2 Uphold | Accept | Checked here: architecture has 3 green-key files, dev-tools-app 2, ganda 19 and nuru 10. Trim the ledger first (RR-ci-tool-01, RR-ci-tool-09). |
| RR-ci-tool-11 | Opportunity | C2 Uphold | Accept | Two of the three lists name the same eight paths. The list in `dev.jsonc` has three, and the classifier adds its own defaults. Fix: the test in the boundary file, because GitHub needs the YAML copy. |
| RR-ci-tool-12 | Opportunity | C2 Uphold | Accept | **Code read again.** `workflow.yml:316-324` is unchanged, and no file under `tools/dev-cli/` names the consumer check. The check now compiles the release pipeline too, so a local run leaves out more than before. |
| RR-ci-tool-13 | Opportunity | C2 Uphold | Accept | The build excludes `telemetry-proof/`, and no workflow runs it. |

### surface

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-surface-01 | Violation | C1 Uphold | Accept | `json-args-emitter.cs:125-149` drops the argument before routing for every app. Fix: filter only when the app has configuration, and never treat a Linux path as a setting. |
| RR-surface-05 | Opportunity | C2 Uphold | Accept | The install command gives stable 3.0.0, and the first program uses the 4.0 handler shape. Compiling it against 3.0.0 was not repeated. |
| RR-surface-07 | Opportunity | C2 Uphold | Accept | The cited links are broken. The count of 27 more documents was not repeated; count again before deleting pages. |
| RR-surface-08 | Opportunity | C2 Uphold | Accept | Both result files in `benchmarks/` contradict the published table. Fix: link to the newest result file. |
| RR-surface-09 | Opportunity | C2 Uphold | Accept | All three sentences were compared with the code and are wrong. |
| RR-surface-10 | Opportunity | C2 Uphold | Accept | The skip reasons refer to finished tasks. One of the three files has no skip, only an old comment (`repl-16-enum-completion.cs:9-16`). |

### x

| ID | Kind | Challenge | Verdict | Why |
|----|------|-----------|---------|-----|
| RR-x-02 | Violation | C2 Uphold | Accept | `completion-emitter.cs:80-85` takes the last word, and `:225-229` in the same file uses the cursor. By reading only; not run. |
| RR-x-03 | Violation | C2 Uphold | Accept | `endpoint-extractor.handler.cs:116-135` does not read `IRequest<T>`, so the result is awaited and dropped without a diagnostic. |
| RR-x-05 | Opportunity | C2 Uphold | Accept | `repl-history.cs:181-199` falls back to the home folder, and many tests set neither option. The counts were not repeated. |
| RR-x-07 | Opportunity | C2 Uphold | Accept | Both callers without a catch are confirmed. Checked here after the drift: still 16 catches in 11 files, now eight in DevCli and seven in `tools/dev-cli/`. |

### Notes on the findings whose code was read again

Eight findings cite code that changed after their only challenge. For seven the change does not touch the claim, so the round 1 verdict stands. RR-devcli-01 is
escalated below. `findings.md` has the new line numbers.

- **RR-core-09:** the change adds the caller's trace as parent. The counters are the same.
- **RR-devcli-08, RR-devcli-09:** the change moved the CI run lookup into its own class. The tag and status code is the same.
- **RR-devcli-14:** when `ReadPackedAssemblyBuildInfo` moves, `ReadAssemblyBuildInfo` has to stay, because the new `FindDebugAssemblies` in the same file uses it.
  Checked here: no org `master` on this machine has the pilot config path, and only Roslynk has the legacy one.
- **RR-devcli-15:** the release job is now in DevCli and has the same shape. `release-pipeline.cs:155-162` runs the check, reads `Environment.ExitCode`, and then
  reads `LastCheckVersionOutcome`. That is one more caller for the closed result to replace.
- **RR-ci-tool-04:** `ResolveRepoRoot` and the layout gate are at `workflow-command.verification.cs:139-148` and `:37-46`. The last sentence of the fix is done:
  `ReadPropsVersion` is gone. What remains is to use `Git.FindRoot()` and to correct the Design text at `:12-14`.
- **RR-ci-tool-12:** neither the YAML step nor the local pipeline changed.

## Escalated (1)

| ID | Kind | Challenge | Verdict | Reason |
|----|------|-----------|---------|--------|
| RR-devcli-01 | Violation | C1 Uphold, on the old code | Escalate | no independent challenge |

The finding says that DevCli ships the decisions of the release job but not the job. That was true when it was challenged. Since task 647 the package source holds
the whole job (`content/any/release/`), with the attestation gate, and nuru uses it. The main part of the fix has therefore landed.

What this session read, as input for a new challenge:

- **Not released yet.** The newest tag is 4.0.0-beta.31, and the change is not in it. The pipeline is opt-in, so each repository has to take it.
- **The copies are still there.** Thirteen other org repositories on this machine have their own `CheckTagPinAsync`.
- **The false promise is still there.** `release-attestation-guard.cs:7-12` and `:104-107` still say what the release job of the repository does, and in a repository
  without the gate that is not true.
- **Likely claim now:** the remaining work is to adopt the shared job and delete the copies, in the other repositories. The count of eighteen repositories
  without the gate was not repeated.

**What settles it:** a challenge of that claim by a reviewer other than claude-opus-5-6. Until then no recommendation may use it. RR-ci-tool-10 and
RR-devcli-15 do not depend on it.

## Revised (29)

The text in force is the corrected claim at the end of the round 2 file, with the lines below. Where the two differ, the lines below win.

### RR-emit-11

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-emit-11.md`.

- **Claim:** delete `GetBuiltInConversion`, the unread `runtimeDIServices` local and the unused `appModel` parameter. Merge the five copies of the `global::` strip, the alias matcher with the main matcher, and the parameter and option tables of the two help emitters.
- **Kept:** the subscriptions to the source and meter named `TimeWarp.Nuru`. `workflow-stage-span.cs` publishes on that name.
- **`TopologicalSort`:** it only orders the output. It can go together with the two Design sentences that ask for the order.

### RR-extract-08

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-extract-08.md`.
Title: Constructed: an options validator that generated code cannot construct is emitted anyway.

- **Claim:** `handler-extractor.options.cs:108` returns the validator's name without checking access or constructors, and `service-resolver-emitter.cs:266` emits `new` for it. An internal validator from another assembly, or one whose constructors all take parameters, does not compile.
- **Withdrawn:** the throw for two validators and the full search. The Design region at `:8-9` chooses both.
- **Fix:** require an accessible type with an accessible constructor without parameters.

### RR-extract-13

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-extract-13.md`.

- **Claim and fix:** delete the members listed in the challenge file. All are unreferenced.
- **Kept:** `AnalyzableMethods` and `IsServiceTypeRegistered`. Both are used.
- `WithPipeline` is also in RR-gen-model-08. Delete it once.

### RR-core-07

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-core-07.md`.

- **Claim:** the converter registry, `ExecutionStrategy`, the suppress attribute, the unread option members, `CompiledRouteBuilder` and `NestedCompiledRouteBuilder` have no product use. The public `Map` overload throws its delegate away, so the last two can go as well.
- **Kept:** `BooleanConverter`, the public `HelpOptions` properties, `AddConfiguration` and `CompiledRoute`.
- **Fix:** first move any conversion case that no route test covers from the two registry tests to a real route. Then delete. This also settles the `Map` overload of RR-core-02.

### RR-core-10

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-core-10.md`.
Title: One Design region and one sample describe the old generator.

- **Claim:** `nuru-route-attribute.cs:14-15` and `endpoint-discovery-basic.cs:14-15` describe registration code that the generator no longer emits.
- **Withdrawn:** the `BooleanConverter` text, which is right, and the allocation text, which the drift removed.

### RR-hosts-08

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-hosts-08.md`.
Title: Constructed: serve --stop says the server stopped when it still answers after 10 seconds.

- **Claim:** `NuruDaemonClient.StopAsync` returns `true` when its deadline passes and the ping still succeeds (`nuru-daemon-client.cs:180-188`). The client Design at `:21-22` is out of date.
- **Withdrawn:** the slow call. The server closes its listener first on purpose (`nuru-daemon-server.cs:41`).
- **Trigger:** the challenge names no way to get there, so it is recorded here as constructed. Read here: `StopAsync` also swallows a failed stop request, which would lead there.
- **Fix:** return a "still answering" result, and correct the client Design sentence.

### RR-parsing-01

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-parsing-01.md`.

- **Claim:** help text loses the punctuation of inline descriptions. This breaks `token.cs:8`, which says a description is everything after the pipe. Three routes in timewarp-flow and timewarp-state show it.
- **Fix:** copy the raw text from the pipe to the stop token, and replace the parser Design sentence at `parser.cs:12-13` that says to skip tokens.
- Round 1 called this an Opportunity. Round 2 found the rule it breaks, so it stays a Violation.

### RR-parsing-10

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-parsing-10.md`.
Title: Constructed: NURU_H004 promises a fallback that does not exist, and the build then fails.

- **Claim:** NURU_H004 is a warning that says a delegate invoker will run. There is none, the route is emitted anyway, and a private method fails with CS0122. A public method in a private nested class gets no warning at all.
- **Withdrawn:** `nameof`. Reporting it follows the Design region at `handler-validator.cs:25-26`, so accepting it is a separate Design change.
- **Fix:** make NURU_H004 an error, do not emit that route, delete the fallback sentence, and check the containing types. Do it with RR-surface-02.

### RR-parsing-12

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-parsing-12.md`.
Title: The runtime package ships a route parser that only the frozen MCP server and tests run.

- **Claim:** generated dispatch never parses a pattern. The MCP server does (`validate-route-tool.cs:16`, `generate-handler-tool.cs:16`), and so do the parser tests.
- **Fix:** delete the MCP server first (RR-hosts-15), then move the parser tests to the parsing project, then remove the `Compile Include` and the `PatternException` JSON registrations.

### RR-parsing-13

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-parsing-13.md`.
Title: The generator parses each pattern twice.

- **Claim:** `pattern-string-extractor.cs:50-65` compiles the pattern, throws the result away and parses the same text again.
- **Fix:** return the syntax tree from the first parse. Keep `Compiler`, `CompiledRoute` and the matchers while the MCP server and the tests use them.

### RR-repl-03

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-repl-03.md`.
Title: Ctrl+Z suspends the app, although every profile binds it to Undo.

- **Claim:** as in the challenge. All four profiles bind Ctrl+Z to Undo, and the terminal suspends the process instead.
- **Withdrawn:** Ctrl+C. Keeping the line at an idle prompt is the session Design (`repl-session.cs:24-25`).
- **Fix overruled.** The challenger wrote: "ignore `SIGTSTP` while the session runs so the existing `(Z, Control)` binding runs". That does not work. **Checked here** in a pseudo-terminal: with the signal ignored, the terminal discards the key and the program reads nothing. The key arrives only when the terminal's signal keys are off.
- **Fix proposed:** do not bind Ctrl+Z on Unix and say so in the profile Design. Undo stays on Ctrl+_ once RR-repl-04 binds the right key code. The other way is to turn the signal keys off while the reader waits, but Ctrl+C then arrives as a key too. Round 1 proposed this too. Round 2 rejected it, because the process still stops and the profile Design chose Undo. So the fix is not confirmed, and the task confirms it first.

### RR-repl-04

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-repl-04.md`.

- **Claim:** on Linux .NET reports other key codes than the profiles bind. Ctrl+J does not accept the line, Ctrl+_ does not undo, Ctrl+H deletes a word (and does nothing in Vi), and Alt with a punctuation mark inserts that mark. Ctrl+M works.
- **Fix:** bind `(D7, Control)` to undo, and `(Enter, Control)` to accept in the binding table **and** in `GetExitKeys`. Move the Alt actions to chords that have a key code. Correct the Oem7 sentence.

### RR-repl-08

**Revise.** Kind: Opportunity (was Violation). Round 2: Uphold, `challenge/drift-1/rr-repl-08.md`.
Title: Paste with Ctrl+V does not try the Wayland clipboard.

- **Claim:** the reader follows the tool order of its Design region, and that order has no `wl-paste` or `wl-copy`. The boundary reviewer measured the result on Wayland: 0.7 s and one byte instead of the text.
- **Fix:** needs a Design change; see Open decisions.

### RR-repl-09

**Revise.** Kind: Opportunity (was Violation). Round 2: Uphold, `challenge/drift-1/rr-repl-09.md`.

- **Claim:** the precedence is the Design (`repl-session.cs:31-32`). What is missing is a message when an app route has the same words.
- **Fix:** report the collision from the REPL validator, and rename the sample route `history`. `help-emitter.cs:29-40` also lists `help`, which the session does not handle.

### RR-repl-13

**Revise.** Kind: Violation. Round 2: Uphold, `challenge/drift-1/rr-repl-13.md`.
Title: Constructed: Alt+. drops empty arguments and splits values that contain a space.

- **Claim:** `repl-console-reader.yank-arg.cs:211-214` drops `""`, and `:60-64` inserts the text without quotes.
- **Withdrawn:** the backslash. It is the yank Design, and a test in `repl-33-yank-arguments.cs` pins it.

### RR-repl-17

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-repl-17.md`.

- **Claim and fix:** delete the members listed in the challenge file, and the tests that only call them. The list replaces the one in the boundary file: twelve buffer members, not eleven.
- **Kept:** `EmptyShellCompletionProvider`, which the generator emits.

### RR-repl-19

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-repl-19.md`.

- **Claim:** the `~` example writes to a folder named `~`. The Emacs page promises arrow keys that the profile leaves out. The "all platforms" sentence and the three Alt rows belong to the Default table and are wrong on Linux.
- **Fix:** correct the two pages. Do the Alt rows after RR-repl-04, and generate the page once RR-repl-15 leaves one table.

### RR-devcli-03

**Revise.** Kind: Opportunity (was Violation). Round 2: Revise, `challenge/drift-1/rr-devcli-03.md`.
Title: dev doctor --fix writes the GitHub token to a clear-text file, for a reason that is not true on every machine.

- **Claim:** the code does what its Design says (`dev-doctor-nuget-checks.cs:16-21`), so it is not a Violation. One reason in that Design, that gh already keeps the token on disk, is false here: gh uses the keyring. The token has the scope `admin:org`.
- **Fix:** needs a Design change; see Open decisions.

### RR-devcli-04

**Revise.** Kind: Opportunity (was Violation). Round 2: Revise, `challenge/drift-1/rr-devcli-04.md`.

- **Claim:** both checks follow the doctor Design, which wants the feed everywhere. The sentence that `check-version` and `release` fail without a token is false for a repository that declares only nuget.org (`nuget-version-service.cs:283-286`).
- **Fix:** correct that sentence now. Limiting the checks needs a Design change; see Open decisions.

### RR-devcli-11

**Revise.** Kind: Opportunity (was Violation). Round 2: Revise, `challenge/drift-1/rr-devcli-11.md`.
Title: Constructed: the AOT toolchain check is stricter than the SDK.

- **Claim:** the check follows its Design (`dev-doctor-dotnet-checks.cs:11-14`). ILCompiler 11.0.1 can also link with `gcc` and brings its own zlib. No org machine without `clang` is known.
- **Fix:** needs a Design change; see Open decisions.

### RR-gen-model-08

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-gen-model-08.md`.

- **Claim and fix:** delete the types and members listed in the challenge file.
- **Kept:** `AutoStartWhenEmpty` and `HasRepl`.
- **Order:** move the readers of `ConstructorDependencyTypesEquatableArray` to `ConstructorParametersEquatableArray` before deleting it. Only three of the unread fields can cause an extra emit: `DefaultValueExpression`, `RequiresConversion` and `StateTypeName`. RR-extract-06 may start to read the first one, so do that finding first.

### RR-ci-tool-02

**Revise.** Kind: Opportunity (was Violation). Round 2: Revise, `challenge/drift-1/rr-ci-tool-02.md`.
Title: On a pull request, the attestation warning gives advice that cannot work.

- **Claim:** the warning itself is the Design. Its advice is wrong on a pull request: attesting master attests a different tree, and the mode `require` would stop the same pull requests.
- **Fix:** on a pull request, leave out both sentences. The text is now in DevCli (`release-pipeline.gates.cs:274-282`, `attestation-verify-runner.cs:171-172`), so the fix reaches every consumer.

### RR-ci-tool-08

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-ci-tool-08.md`.
Title: The build stage does not compare the packages with the packable projects.

- **Claim:** only the release (`release-pipeline.cs:269`) and a carried package set (`workflow-command.green-key.cs:102`) compare them. A new project that is missing from the build list fails after the tag and the GitHub Release exist, with a message that points to the wrong cause.
- **Fix:** compare in the build stage as well. Keep the hand-written list, because two of its projects are not packable.

### RR-ci-tool-09

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-ci-tool-09.md`.
Title: Some green-key code serves a finished trial or inputs that do not exist.

- **Claim:** much less than a quarter. Delete `GreenKeyShadow`, the flag `StoreAvailable`, the argument `carryArtifact`, and the reads of `GREEN_KEY_PIPELINE` and `GREEN_KEY_RUNNER_IMAGE`.
- **Kept:** `FormatWould`, `NormalizePipeline`, the image lines and the script slot. They run today, or the manifest layout shared with ganda needs them.

### RR-surface-02

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-surface-02.md`.

- **Claim:** a local function that is not static gets NURU_H001, whose text recommends a local function. A static one gets the warning NURU_H004, and the generated call does not compile.
- **Fix:** reject every local function with its own text, remove the advice from H001, H003 and the Design region, and change the guide example (`aot-compilation.md:180`, `:186`). Do it with RR-parsing-10.

### RR-surface-04

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-surface-04.md`.

- **Claim:** a route that is tried earlier converts a shared option before it compares its own words, and returns 1. It can reject a valid command of another route.
- **Example replaced:** `ship now --ratio {ratio:double}` rejects `zoom --ratio fast`. The pair in the boundary file does not fail, because `zoom` is tried first.
- **Fix:** convert after the word and count checks. The test needs the new pair. Enabling the skipped test proves nothing.

### RR-surface-12

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-surface-12.md`.
Title: Old scripts, reports and trials can go.

- **Claim:** delete `.agent/workspace/`, the five `tests/scripts/run-*.cs`, `tests/scripts/test-mcp-server.cs`, the delegates test app and `spikes/roslynk-cli/`.
- **Kept:** `benchmark-daemon-concurrency.cs`, `tests/test-apps/Directory.Build.props` (a test uses it to find the repository) and the test plans until someone reads them.
- **Glossaries:** move the terms that still hold to the root `glossary.md`, then change the links.

### RR-x-04

**Revise.** Kind: Violation. Round 2: Revise, `challenge/drift-1/rr-x-04.md`.
Title: Constructed: NURU055 promises that runtime DI handles a cycle, and nothing here does.

- **Claim:** the text says this mode "handles cycles via lazy resolution" (`diagnostic-descriptors.service.cs:64`, `:68`). Nothing in this repository does that, and the mode then reports nothing about the cycle.
- **Fix:** delete that sentence. The skipped validation is the Design and stays. What the Microsoft container does with a cycle was not run.

### RR-x-06

**Revise.** Kind: Opportunity. Round 2: Revise, `challenge/drift-1/rr-x-06.md`.

- **Claim:** as in `synthesis.md`, without `interceptor-emitter.method-body.cs:136` and `route-matcher-emitter.cs:108`, which split no words. The alias split is at `route-matcher-emitter.alias-match.cs:55`. The note on the score of an alias holds.
- **Fix:** one list of word forms on the route, each with its own score. The smaller findings do not wait for it.

## Open decisions

Each needs the owner. None blocks this review. The task for the finding waits for the answer, and the questions belong in `recommendations.md`.

| Findings | Question | Effect |
|----------|----------|--------|
| RR-devcli-03 | May `dev doctor --fix` keep writing the gh token to the user's `NuGet.Config` in clear text? | If not, delete the token part of the fix. |
| RR-devcli-04 | Should doctor ask for the GitHub Packages feed only in repositories that declare it? | If so, both checks follow `PackageFeedsResolver`. This removes most of the need behind RR-devcli-03. |
| RR-devcli-11 | Should the AOT check accept `gcc` and stop asking for the zlib headers? | If not, the finding closes with no change. |
| RR-repl-08 | Should Ctrl+V try `wl-paste` first on Wayland, or should the clipboard code go? | Deleting it also removes Amuru from the runtime package (`synthesis.md`). |
| RR-core-04 | Do the session and command lifetimes stay? The core reviewer found no org repository that uses them. | If they go, RR-emit-08 goes with them. |

## Fixes that depend on another row

These add to the table in `synthesis.md`.

| Findings | Order |
|----------|-------|
| core-02, core-07 | Delete the `Map` overload and the builder types in one task. |
| hosts-15, parsing-12, parsing-13 | MCP server first, then the runtime parser. `Compiler` can go only when no caller is left. |
| repl-04, repl-03, repl-19 | Bind Ctrl+_ first, then drop Ctrl+Z on Unix, then correct the page. |
| surface-02, parsing-10 | One task, one accessibility check. |
| extract-06, gen-model-08 | Default values first, because that fix may start to read a field that gen-model-08 deletes. |
| extract-13, gen-model-08 | Both name `WithPipeline`. |

Status: complete
