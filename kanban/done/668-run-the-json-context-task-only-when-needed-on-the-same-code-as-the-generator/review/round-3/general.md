# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 07221bd3252805dcef66f1b05c232deb2a0d47aa..56314c4511b01d8b6116f8601a80f3d98ffddfea
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:60

Violation, resolved. NURU_H010 was reported falsely in design-time builds because the context file was left out of that compilation. Design-time builds now include an existing context, do not generate one, and do not report the warning. The flag now reaches the generator as the NURU_DESIGN_TIME_BUILD symbol, and generator-60 checks both the targets file and the generator.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/668-run-the-json-context-task-only-when-needed-on-the-same-code-as-the-generator/work.md:48

Opportunity, resolved. The recorded validation did not cover the reach of the change. How to validate now records a runfile cache clear, the multi-file CI assembly with the three zsh failures passing in a rerun, and verify-samples building all 68 samples.

### M3 — Severity: nit — Status: fixed

- Location: changelog.md:11

Opportunity, resolved. Unreleased has an entry for NURU_H010 that names the warnings-as-errors effect, and one for skipped unchanged builds and extraction errors that now fail the build.

### M4 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:64

Violation, resolved. Exposing DesignTimeBuild as a CompilerVisibleProperty rewrote the shared GeneratedMSBuildEditorConfig file, so the first regular build after each design-time build ran the compiler again. The property is gone. _IncludeNuruJsonContext now appends NURU_DESIGN_TIME_BUILD to DefineConstants in design-time builds only, after the SDK has hashed DefineConstants into its compile cache, and the generator reads the symbol from the parse options. Targeted check, run to confirm this one bug: 'dotnet msbuild -t:Build', then '-t:Compile' with DesignTimeBuild, SkipCompilerExecution, ProvideCommandLineArgs and NonExistentFile set, then '-t:Build' again, on a temporary SDK 11.0.101 project importing the real targets. The symbol was in the compiler arguments, the shared editorconfig and cache files were unchanged, and the last build skipped CoreCompile with the same assembly timestamp. Recurrence: Should_skip_compilation_after_an_intervening_design_time_build in generator-60, which is in the standalone CI list.

## Reviewer notes

I reviewed the delta from 07221bd32 to 56314c451: the targets file, the generator's switch from analyzer config options to parse options, the updated generator-60 tests, and the updated work.md record. I also checked the SDK's compile target order. The SDK writes its compile dependency cache, which includes DefineConstants, before CoreCompile, so a symbol added right before CoreCompile does not change that cache. The task's own inputs file is not written in design-time builds, so it does not pick up the symbol either. A targeted check with the real targets confirmed that the symbol reaches the design-time compiler arguments and that the next regular build skips the compiler. The new regression test covers the same sequence and runs in the standalone CI phase. The recorded results cover the fix. The restatement still matches the task, so there is no misread. M4 is fixed, M1 to M3 stay fixed, and there are no new findings.
