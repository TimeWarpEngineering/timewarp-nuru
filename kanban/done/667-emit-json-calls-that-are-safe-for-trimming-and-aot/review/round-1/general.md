# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 61dd791b63fd4a21f08497bf6964eccc8ebab9ad..eda1f6fba9c78c5bc884482c13cc5d495b6234d3
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs:138

Violation. Removing the IL codes from the root NoWarn stops this test from compiling. Trigger (produced): the standalone CI phase (tests/ci-standalone/run-standalone-tests.cs lists generator-68) runs it as a file-based app, which defaults to PublishAot=true, and tests/Directory.Build.props sets TreatWarningsAsErrors=true. Confirmed with one targeted command, run because generator-75 needed a fix for the same reason: `dotnet build tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs`. It reports error IL2026 at 138 (Assembly.Load(byte[])) and 142 (Assembly.GetType(string)), and error IL2075 at 143 and 144 (Type.GetProperty). Impact: the standalone CI phase fails and the AddLogging coverage does not run. Fix: this is a Roslyn host that loads an emitted assembly and needs the JIT, so add `#:property PublishAot=false` and a Design line giving the reason, as generator-75 does. The file is in CiTestExcludes, so the directive does not reach the multi-mode assembly. Recurrence: the standalone phase catches this; run it before handoff (M3).

### M2 — Severity: bug — Status: open

- Location: tests/timewarp-nuru-tests/generator/generator-62-delegate-behavior-command-classes.cs:78

Violation. `command.GetType().GetProperties()` on an object is the IL2075 pattern, and the root NoWarn no longer hides it. Trigger (produced): running this file alone (`dotnet run <file>` or `dev test <file>`), where PublishAot defaults to true and tests/ treats warnings as errors. The CI multi-mode assembly sets RunAnalyzersDuringBuild=false, so CI does not show it. Found by reading the code; not run, because the one targeted command was used on M1. Impact: the documented single-file test run stops compiling. Fix: confirm by running the file alone, then put a method-level [UnconditionalSuppressMessage] for IL2075 with a justification on DbcTraceBehavior.HandleAsync, or read the properties without reflection. Do not add `#:property PublishAot=false` here: this file is compiled into the multi-mode assembly, which processes transitive directives. Recurrence: run each test file that uses reflection on its own after changing root NoWarn.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/667-emit-json-calls-that-are-safe-for-trimming-and-aot/work.md:31

Opportunity. The recorded validation does not cover the change. The root NoWarn reaches every project and file-based app that imports the root Directory.Build.props (tests, tools/dev-cli, runfiles, tests/devcli-consumer-check), and the emitter change reaches every generated app. `### How to validate` records `./bin/dev build`, four test files and the audit. It has no standalone-phase run, no multi-mode CI run, and no compile of tools/dev-cli or tests/devcli-consumer-check, which set PublishAot=true and suppress only IL2104 and IL3053 themselves. Impact: M1 was missed. Fix: after fixing M1 and M2, clear the runfile cache, run the standalone phase (`dotnet run tests/ci-standalone/run-standalone-tests.cs`) and the CI multi-mode tests, run `dev self-install` and `dotnet build` in tests/devcli-consumer-check, and record the commands and results in work.md. Fix any other IL diagnostics they report. Recurrence: these are the existing CI stages; no new check is needed.

## Reviewer notes

Reviewed the diff from the merge base to eda1f6fba against the task, the implementer's restatement and the recorded results.

Emitter: the generated static local function calls JsonSerializerContext.GetTypeInfo(typeof(T)) and the Serialize(object, JsonTypeInfo) overload, and neither requires unreferenced or dynamic code. The order (user context, built-in context, ToString()) is unchanged, and a missing type or serialization failure still falls through. Terminal write errors are no longer swallowed by the serialization catch, which is an improvement. Each call site emits the function in its own handler, success or renderer-fallback scope beside a single result local, so I found no duplicate-name case. The CA2263 problem noted in repo-config-service.cs concerns JsonSerializerOptions, not the context method used here.

Schema writer: casting "null" to JsonNode selects the non-generic Add and gives the same schema.

Suppressions: all seven codes are gone from the root props and the audit baseline matches. PublishAot=false in generator-75 is a reasoned JIT-only test host setting, not a silenced product check. The new assertions there pin the metadata overload and reject both old Options calls. The renames in routing-39 and mcphost-08 do not change what is tested.

Reach of the NoWarn removal: this is where the change is incomplete. generator-68 fails to compile (M1, confirmed), generator-62 has the same exposure when run alone (M2, by reading), and the recorded validation did not cover the affected projects (M3).

The restatement matches the task, so there is no misread to record.
