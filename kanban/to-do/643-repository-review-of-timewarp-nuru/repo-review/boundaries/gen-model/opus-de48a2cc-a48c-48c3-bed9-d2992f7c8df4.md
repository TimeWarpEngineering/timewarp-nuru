# Boundary `gen-model`

- Reviewer: claude-opus-5-6 / de48a2cc-a48c-48c3-bed9-d2992f7c8df4
- Date: 2026-12-23
- Snapshot: 6459de92a (source checkout HEAD 61681cec1, empty `git status`; the only difference is the excluded host folder)
- Scope: the `gen-model` row of `scope.md`. File budget 70. All 67 files were read.

Paths are relative to `source/timewarp-nuru-analyzers/generators/`, except paths that start with `source/` or `an/`.
`an/` stands for `source/timewarp-nuru-analyzers/`.

Nothing in the repository was built. "Checked" means one of these:

- A small app was built and run in a temporary folder against the published `TimeWarp.Nuru` 4.0.0-beta.30.
- A text search was run over the source, or over the org `master` checkouts.

"Read" means the code was read and the failure was not run.

This reviewer is the same model as the earlier boundary reviewers, and read the findings index first. Agreement between the
files is not independent confirmation.

## Findings

Ranked: Violations first, then Opportunities. Every Violation here has a constructed trigger. No org app was found that hits one.

### RR-gen-model-01

**Kind:** Violation, constructed. **Title:** A command in a group can lose to a more general command, because the group words do not count.

**Location:** `ir-builders/ir-route-builder.cs:51-52`, `:17-18`; `ir-builders/ir-group-builder.cs:9-10`, `:32-36`;
`extractors/endpoint-extractor.cs:186`; used at `emitters/interceptor-emitter.method-body.cs:136`

Routes are tried in order of `ComputedSpecificity`. The score adds up the route's own segments and leaves out its group prefix. A
literal is worth 1000, so each group word costs a route 1000 points against a route that spells the same word in its pattern.

The two Design regions disagree. `ir-route-builder.cs` says "the segments passed in include prefix segments". `ir-group-builder.cs`
says `Map` "extracts segments from the pattern only, without the prefix". The code does the second, so the score is not what the
first one describes.

- **Checked**, both forms. Neither build gave a warning.

  | Routes | Input | Ran |
  |--------|-------|-----|
  | `Map("admin {name}")` (1100) and group `admin` with `Map("status")` (1000) | `admin status` | `admin {name}` with `status` |
  | group `admin` with `[NuruRoute("config")]` and a parameter (1100), nested group `admin config` with `[NuruRoute("list")]` (1000) | `admin config list` | `config {key}` with `list` |

- **Trigger (constructed):** the pairs above. The capabilities of ganda and 26 org dev CLIs were compared. Ganda has seven pairs where one
  route could take another's input, all in one group, and all in the right order.
- **Impact:** the literal command cannot be reached, and a different command runs with a wrong argument.
- **Fix:** make the score a computed property of `RouteDefinition`, over the prefix words and the segments. `Literals` already joins the
  two. Then delete the `ComputedSpecificity` parameter and both sums. Correct the Design line in `ir-route-builder.cs`.
- **Recurrence:** one owner for the score. A routing test for each row of the table.

### RR-gen-model-02

**Kind:** Violation, constructed. **Title:** `ConfigureServices((services, configuration) => ...)` does not compile when it uses the configuration.

**Location:** `models/app-model.cs:55`; `ir-builders/ir-app-builder.services.cs:86-90`;
`interpreter/dsl-interpreter.app-config.cs:198-298`; `emitters/interceptor-emitter.scopes-and-runtime-di.cs:180-190`;
the overload is `source/timewarp-nuru/builders/nuru-app-builder/nuru-app-builder.configuration.cs:54`

The model keeps the lambda as one string of body text. It has no place for the second parameter. The emitted method takes only
`services`, so the body names a variable that does not exist.

- **Checked:** with `UseMicrosoftDependencyInjection()`, a body that reads `configuration["KEY"]` fails with CS0103 in
  `NuruGenerated.g.cs`. `AddConfiguration()` makes no difference.
- Source-generated DI does not run the body, so there the configuration is never passed either (read).
- **Trigger (constructed):** any use of the second parameter with runtime DI. No org app or nuru test calls this overload.
- **Impact:** a public overload cannot do the one thing it adds. The error is in generated code. The Design region of the runtime
  builder describes it as working.
- **Fix:** either carry both parameter names in the model, as `LoggingConfiguration` carries `LambdaParameterName`, and pass the
  configuration to the emitted method, or delete the overload. No org app uses it, so deletion is the smaller step.
- **Recurrence:** the test proposed in RR-core-02 that visits every public builder method, extended to compile the output of each overload.

### RR-gen-model-03

**Kind:** Violation, constructed. **Title:** A class in a referenced library gets an empty configuration, with no warning.

**Location:** `locators/add-configuration-locator.cs:5-21`, `:40-53`, `:226-249`; `emitters/interceptor-emitter.method-body.cs:69-80`

The generator writes the code that loads `appsettings.json`, environment variables and arguments only when it finds a use of
configuration. It looks for that in the syntax of this compilation. A constructor in a referenced assembly has no syntax here, so it
is missed. The generator does know that constructor: it writes the call and passes a blank `IConfiguration`.

The Design region gives the rule: "registered services, behaviors, and mediator-resolved types all receive the generated configuration
root through them". A registered service from a library is not covered.

- **Checked:** a library class that takes `IConfiguration` and reads a value set as an environment variable.

  | Library class | Without `AddConfiguration()` | With it |
  |---------------|------------------------------|---------|
  | service, registered with `AddSingleton<ISettings, Settings>()` | value missing | value found |
  | endpoint handler, through `NuruEndpointAssembly` and `UseDirectInvoke()` | value missing | value found |

  The same service declared in the app's own project is found by the constructor rule (read).
- **Trigger (constructed):** moving such a class from the app into a library. Roslynk is the one org app with referenced endpoints, and
  its configuration reader is in the app project.
- **Impact:** settings stop applying after a refactoring that changes no behavior, and nothing reports it.
- **Fix:** also decide from the model. `ServiceDefinition`, `HandlerDefinition` and `BehaviorDefinition` already list the constructor
  dependencies by type, wherever the class is declared. Set `HasConfiguration` when one of them is a configuration type. The syntax search
  is then needed only for types that runtime DI or the mediator builds unseen.
- **Recurrence:** a generator test with the service in a second compilation.

### RR-gen-model-04

**Kind:** Violation, constructed. **Title:** `-s` alone never reaches an app's default command.

**Location:** `models/built-in-flags.cs:30-36`; `emitters/route-matcher-emitter.cs:145-151`

A command with no literal words skips inputs that are built-in flags. The list includes `--search` and `-s`. They are not flags on
their own: the generated code handles them only after `--capabilities`. So the default command steps aside, and nothing else answers.

They came in with commit 2f5dfd8c4, which added `--capabilities --search`. The same facts are kept three times in this file, "in sync" by comment, and
a fourth time in `route-matcher-emitter.cs:146`, which already leaves `--search` and `-s` out.

- **Checked:** with `Map("--silent,-s? --extra,-x?")`, `-x` runs and `-s -x` runs. `-s` prints "Unknown command. Use --help for usage."
- **Trigger (constructed):** a default command with a flag `-s` or `--search`. The org has seven options with the short form
  `s`. The five that were read take a value, and none of the seven is on a default command.
- **Impact:** one valid input fails, only when it is alone, and the message does not say why.
- **Fix:** take `--search` and `-s` out of `PatternMatchExpression`, and build that text from `HelpForms`, `VersionForms` and
  `CapabilitiesForms`. Delete `All`, `SearchForms`, `JsonArgsForm` and `IsBuiltInFlagRoutePattern`, which nothing reads.
- **Recurrence:** one list. A routing test with a lone `-s`.

### RR-gen-model-05

**Kind:** Violation, constructed. **Title:** Framework types are recognized by the start of their name.

**Location:** `models/framework-services.cs:40-47`, `:99-122`; also decides at `an/validation/service-validator.cs:244`

`IsFrameworkServiceType` uses `StartsWith`. `IConfigurationSection` starts with `IConfiguration`, and `ILoggerProvider` starts with `ILogger`.
Both count as provided by Nuru, so validation accepts them.

- **Checked:** a registered service that takes `IConfigurationSection` builds without a diagnostic from Nuru, then fails with CS0266 in
  `NuruGenerated.g.cs`.
- `LoggerExpressions.IsLoggingServiceType` compares full names, and its Design region says why. This class did not follow.
- **Trigger (constructed):** a service constructor with such a type. The org's Nuru apps have none.
- **Impact:** a compile error in generated code, in place of NURU's message that the service is not registered.
- **Fix:** compare the full name up to `<`, as `LoggerExpressions` does. Delete the `ILogger` branch of `GetInitExpression`: its one caller
  sends logging types to `LoggerExpressions` first. Delete the `IOptionsSnapshot` and `IOptionsMonitor` tests, which the `IOptions` prefix
  already covers, together with the null they lead to (RR-parsing-11).
- **Recurrence:** one closed table of framework types with their expression. RR-emit-09 proposes the resolver that would hold it.

### RR-gen-model-06

**Kind:** Opportunity. **Title:** NURU_I001 covers `RunAsync` but not `RunReplAsync`.

**Location:** `locators/run-async-locator.cs:20`, `:99-119`; `locators/run-repl-async-locator.cs`; `nuru-generator.cs:201-211`

Both methods throw when the generator did not intercept the call. For `RunAsync` the build warns first. For `RunReplAsync` it does not.

- **Checked:** `static Task Go(NuruApp other) => other.RunReplAsync();` builds with no warning and throws "RunReplAsync was not intercepted.
  Ensure AddRepl() is called and the source generator is enabled." Both conditions in that message were met.
- **Trigger:** a `RunReplAsync` call on an app that comes from a parameter or a property. No org app outside nuru calls the method.
- **Impact:** a failure that the build could report shows up at run time, with advice that does not help.
- **Fix:** let `RunAsyncLocator` accept both names, and compare each call with the sites of its own method. Delete `RunReplAsyncLocator`,
  which nothing calls.
- **Recurrence:** the shared locator. The test of NURU_I001 gets a `RunReplAsync` case.

### RR-gen-model-07

**Kind:** Opportunity. **Title:** 22 of the 27 locators are dead.

**Location:** `locators/`, every file except `add-configuration-locator.cs`, `build-locator.cs`, `create-builder-locator.cs`,
`referenced-endpoint-locator.cs` and `run-async-locator.cs`

The interpreter reads the builder calls now, and attributes are found with `ForAttributeWithMetadataName`. The 22 files hold 1,115 lines and
are near copies of each other. Most differ only in a method name.

Three of the five live ones also have dead parts: `BuildLocator.Extract`, `CreateBuilderLocator.Extract` and `RunAsyncLocator.Extract`.

- **Checked:** a search of `source/`, `tests/`, `tools/` and `runfiles/` finds no reference to the 22 classes outside their own files.
- **Trigger:** each repo-wide rename or region sweep. Task 580 and the TWA0023 rename both edited these files.
- **Impact:** a reader looking for how `Map` is found opens `map-locator.cs`, which plays no part. `WithOptionLocator` looks for a method the
  interpreter does not support.
- **Fix:** delete the 22 files and the three `Extract` methods.
- **Recurrence:** the classes are `internal`, so an analyzer for unused internal types can report them. Which rule fits was not tested.

### RR-gen-model-08

**Kind:** Opportunity. **Title:** The model carries types and fields that nothing sets or reads.

**Location:** listed below, all in `models/`

| Code | State |
|------|-------|
| `delegate-signature.cs` (152 lines) | no reference |
| `group-hierarchy.cs` (90 lines) | no reference |
| `pipeline-definition.cs` (119 lines), `RouteDefinition.PipelineDefinition` | always null; `WithPipeline` has no caller |
| `ReplModel`, all fields but `AutoStartWhenEmpty` | never read. The defaults are already wrong: history 100 and `... `, where `ReplOptions` has 1000 and `>> ` |
| `BehaviorDefinition.AppliesToBehaviorScope`, `BehaviorScope`, `ForCommands`, `ForQueries` | the scope is never read |
| `BehaviorDefinition.StateTypeName`, `HasCustomState`, `EffectiveStateTypeName` | never read |
| `ParameterBinding.ConverterTypeName` | every factory sets null |
| `ParameterBinding.RequiresConversion`, `DefaultValueExpression`, `HasDefaultValue`, `IsFromRoute` | never read by an emitter |
| `ServiceDefinition.Singleton`, `Scoped`, `Transient`, `ShortServiceTypeName` | no caller |
| `ServiceDefinition.ConstructorDependencyTypesEquatableArray` | "kept for compatibility"; the same types are in `ConstructorParametersEquatableArray` |
| `AppModel.Queries`, `Commands`, `HasServices`, `HasBehaviors`; `GeneratorModel.AllConverters`; `ExtractionResult.Merge` | no caller |
| `RouteDefinition.HasRequiredParameters`; `HandlerDefinition.HasParameters`; `LiteralDefinition.NormalizedValue`; `OptionDefinition.AllForms`; `InterfaceImplementationDefinition.ShortInterfaceName` | no caller |

`PipelineDefinition` also breaks the rule of this folder. `MiddlewareDefinition.Configuration` is an `ImmutableDictionary`, which
compares by reference. One route with middleware would defeat the emit cache that `EquatableArray` exists for.

- **Checked:** by a word search over `source/`, `tests/`, `tools/`, `runfiles/` and `benchmarks/`. Names shared with another type were then checked by hand.
- **Trigger:** each reader, and each new field that is threaded through a factory with ten parameters.
- **Impact:** the Design regions describe behavior that does not exist, such as an empty state class per behavior and an authorization step.
  Unread fields also take part in equality, so a change in one re-runs the emit for nothing.
- **Fix:** delete them. Replace `ReplModel` by one bool. `ConstructorDependencyTypesEquatableArray` still has readers in the dependency graph
  and the validator; move those to `ConstructorParametersEquatableArray` first.
- **Recurrence:** the records are `public`, so unused-member rules skip them. Make them `internal`. The one other project that uses
  them is `timewarp-nuru-build`, which `an/global-usings.cs` already names as a friend. No test names a model type in code.

### RR-gen-model-09

**Kind:** Opportunity. **Title:** Each builder method is written three times for one implementation.

**Location:** `ir-builders/ir-app-builder.cs:28`, `:261-296`; `ir-builders/ir-route-builder.cs:127-138`;
`ir-builders/ir-group-builder.cs`; `ir-builders/abstractions/`

`IrAppBuilder<TSelf>` copies the self-typed shape of the runtime builder. The only type that closes it is `IrAppBuilder`. The interpreter works
through the interfaces, so the typed return values are not used there. A new builder call needs a method, an interface member and an explicit
implementation that forwards.

The interface is also incomplete. `IIrAppBuilder.Build()` takes no intercept site, so the interpreter has to use the concrete class
(`interpreter/dsl-interpreter.route-modifiers.cs:191`). `UseTerminal` is declared at all three places and does nothing.

- **Trigger:** each new builder method. `AddServeRoute`, `AddMcpRoute` and `UseDirectInvoke` each paid this.
- **Impact:** 168 lines of interfaces and about 45 lines of forwarding, with no second implementation.
- **Fix:** one sealed, non-generic `IrAppBuilder`, with void methods. `IrRouteBuilder` and `IrGroupBuilder` take their parent as a common
  base type that has `Map`, `WithGroupPrefix` and the register action. Delete `ir-builders/abstractions/`. RR-core-08 proposes the same for the
  runtime builder, and the reason to mirror it ends with that.
- **Recurrence:** none needed once there is one declaration per method.

### RR-gen-model-10

**Kind:** Opportunity. **Title:** The message type of a route is a string.

**Location:** `models/route-definition.cs:36`, `:60`, `:6`; `models/app-model.cs:110-114`; `ir-builders/ir-route-builder.cs:73-89`;
`extractors/endpoint-extractor.properties.cs:44-61`; `extractors/endpoint-extractor.cs:114`; `emitters/capabilities-emitter.cs:419-426`

`MessageType` has four legal values, listed in a Design region. Five files write or compare the text. The emitter maps any other text to
`"Unspecified"`, so a misspelling is accepted.

- **Trigger:** a new message type, or a typing error in one of the five files.
- **Impact:** a route's kind is wrong in `--capabilities`, and tools that decide whether a call is safe read it there. No wrong value was found today.
- **Fix:** an enum beside `HandlerKind` and `BindingSource`, which are already enums in the same model.
- **Recurrence:** the enum, with a switch that has no default case.

## For synthesis

One defect was found while checking RR-gen-model-03. Its cause is outside this boundary, in `extractors/endpoint-extractor.handler.cs:116-136`.

- `InferReturnTypeFromInterfaces` accepts only `IQuery`, `ICommand` and `IIdempotentCommand`. For `[NuruRoute("plain")] class Plain : IRequest<string>`
  with a nested handler, it returns a plain `Task`, and the result is dropped.
- **Checked:** the handler returns "RESULT". The app prints nothing and exits 0, and the build gives no diagnostic.
- **Constructed:** no org endpoint of this form was found. It is a candidate for `RR-x`, or for a merge with RR-extract-12 (response type of a request).

## Notes for the challenger

- Quickest to check: 01, 02, 04 and 05. Each is one small app.
- For 01, the comparison of org commands used `--capabilities`, with the scores rebuilt from its output. Commands hidden from it were not compared.
- For 03, one can argue that calling `AddConfiguration()` is the answer. The Design region says the generator detects the need, and it does so for the
  same class in the app project.
- The probes ran against the published beta.30, not the snapshot. The lines cited are from the snapshot.
- Not raised: `EquatableArray`, `LocationInfo` and `EnumInfo` do what their Design regions say. `generator-37` tests the caching. An edit in the file
  that calls `RunAsync` always re-runs the emit, because the intercept data depends on that file's content.
- Not measured: the transforms walk every type of a referenced endpoint assembly again when the compilation changes
  (`locators/referenced-endpoint-locator.cs:142-172`). A generator driver timing on Roslynk would settle whether that matters.

## Coverage

| Area | Status | Reason |
|------|--------|--------|
| `locators/` | examined | every file read; the small near-copies were read by comparison with one full file |
| `models/` | examined | every file read |
| `ir-builders/` with `abstractions/` | examined | every file read |
| `generator-37` caching test | sampled | its Design region and assertions |
| Neighbours (`emitters/`, `extractors/`, `interpreter/`, `nuru-generator*.cs`) | sampled | read for these findings only; their own boundaries review them |
| Org repositories | sampled | text searches of `master` checkouts, and `--capabilities` of ganda and 26 dev CLIs |

Status: complete
