# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 07221bd3252805dcef66f1b05c232deb2a0d47aa..56314c4511b01d8b6116f8601a80f3d98ffddfea
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:60

Violation, resolved. NURU_H010 was reported falsely in design-time builds because the context file was left out of that compilation. Design-time builds now include an existing context, do not generate one, and do not report the warning. The flag now reaches the generator as the NURU_DESIGN_TIME_BUILD symbol, and generator-60 checks both the targets file and the generator.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/668-run-the-json-context-task-only-when-needed-on-the-same-code-as-the-generator/work.md:48

Opportunity, resolved. The recorded validation did not cover the reach of the change. How to validate now records a runfile cache clear, the multi-file CI assembly with the three zsh failures passing in a rerun, and verify-samples building all 68 samples.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: changelog.md:11

Opportunity, resolved. Unreleased has an entry for NURU_H010 that names the warnings-as-errors effect, and one for skipped unchanged builds and extraction errors that now fail the build.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:64

Violation, resolved. Exposing DesignTimeBuild as a CompilerVisibleProperty rewrote the shared GeneratedMSBuildEditorConfig file, so the first regular build after each design-time build ran the compiler again. The property is gone. _IncludeNuruJsonContext now appends NURU_DESIGN_TIME_BUILD to DefineConstants in design-time builds only, after the SDK has hashed DefineConstants into its compile cache, and the generator reads the symbol from the parse options. Targeted check, run to confirm this one bug: 'dotnet msbuild -t:Build', then '-t:Compile' with DesignTimeBuild, SkipCompilerExecution, ProvideCommandLineArgs and NonExistentFile set, then '-t:Build' again, on a temporary SDK 11.0.101 project importing the real targets. The symbol was in the compiler arguments, the shared editorconfig and cache files were unchanged, and the last build skipped CoreCompile with the same assembly timestamp. Recurrence: Should_skip_compilation_after_an_intervening_design_time_build in generator-60, which is in the standalone CI list.

## Reviewer summary

I reviewed the round 2 fix for task 668 at commit 56314c451. M4 is fixed, I found nothing new, and no finding is open. The disposition is clean.

What changed: the build no longer exposes DesignTimeBuild through the config file that editor builds and regular builds share. The targets file now adds a compiler symbol, NURU_DESIGN_TIME_BUILD, just before the compile step, and only in design-time builds. The generator reads that symbol to hold back NURU_H010.

I ran no full build, test suite or audit. I ran one targeted check on M4, in two passes, because it was the open bug. It used a small SDK 11.0.101 project in a temporary folder that imports the real targets file, and I have since removed it.
- Regular build, design-time build, regular build: the last build skipped the compiler and the assembly timestamp did not change.
- The first pass's design-time build skipped the compile step, so I repeated it with the NonExistentFile property set to force that step to run. The symbol reached the compiler arguments, the shared config and cache files did not change, and the next regular build again skipped the compiler.

The recorded results cover the fix: a Release build, all seven generator-60 tests including a new one for this build sequence, and an audit with no failures. The full CI assembly and the 68 samples were recorded in the earlier fix pass, and the record does not say they were rerun after this small change. CI will cover the test assembly.

The implementer's restatement still matches the task, so there is no misread to record. I added a round 3 line with the disposition to the Results section of work.md. The branch is 11 commits behind master.
