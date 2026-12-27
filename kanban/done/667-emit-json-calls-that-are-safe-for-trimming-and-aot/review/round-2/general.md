# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: eda1f6fba9c78c5bc884482c13cc5d495b6234d3..515a64b29db5d8cdf30dd7db8bbafbc1536ce8c9
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs:2

Violation. Removing the IL codes from the root NoWarn stopped this standalone-phase test from compiling (IL2026 and IL2075 on Assembly.Load, Assembly.GetType and Type.GetProperty). Fixed in f56e53da7: the file sets `#:property PublishAot=false`, and its Design region says that loading the emitted assembly requires a JIT host. It is in CiTestExcludes, so the directive does not reach the multi-mode assembly. work.md records all 8 cases passing and the standalone phase passing.

### M2 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-62-delegate-behavior-command-classes.cs:92

Violation. `command.GetType().GetProperties()` raised IL2075 when this file ran alone. Fixed in f56e53da7: DbcTraceBehavior reads bound values through IDbcGreet and IDbcDeploy, which the routes implement, and checks the status route's generated type name against CommandTypeName. No suppression was added and the expected values are unchanged. A null or unexpected command now throws instead of recording an empty string. work.md records that the implementer reproduced the error and that the file then passed on its own.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/667-emit-json-calls-that-are-safe-for-trimming-and-aot/work.md:38

Opportunity. The recorded validation did not cover everything the root NoWarn and emitter changes reach. Fixed: work.md now records the cache clear, the build, both fixed files, the standalone phase (57 files), the multi-mode CI run (2,499 passed, 6 skipped, 0 failed), dev self-install, the devcli-consumer-check build with zero warnings, and the audit with zero failures.

## Reviewer notes

Reviewed the delta eda1f6fba..515a64b29: two test files and the kitchen record. I also re-read the product diff against the task and the restatement.

generator-68: PublishAot=false is a reasoned setting for a host that loads an emitted assembly, not a silenced product check, and it stays out of the multi-mode assembly.

generator-62: typed interfaces replace property enumeration, so the trim warning is gone at its cause. The three recorded-command assertions are unchanged, so each app must still give its behaviors its own command class with the right bound values. The status route used to record its empty property list; it now checks that the instance's type name equals CommandTypeName. The generator emits both from the same class name, and an unexpected command throws. I do not consider this a weakened test.

Reach of the NoWarn removal: I searched tests, tools and runfiles for reflection, dynamic loading and JSON calls without type metadata. The remaining JSON calls use generated metadata, and the reflection that needs the JIT is in generator-68 and generator-75, which both opt out of AOT. Samples and benchmarks do not import the root props, so the removal does not affect them. Generated files carry a blanket pragma, so their compile-time warnings were never governed by the root NoWarn.

Validation record: it now covers the standalone, multi-mode, AOT dev CLI and consumer-check stages that round 1 asked for. I read that record and did not re-run it.

A trial merge with master reported no conflicts. The JSON code master added in the dev CLI uses JsonElement reads, which raise no trim warnings.

The restatement matches the task. No new findings.
