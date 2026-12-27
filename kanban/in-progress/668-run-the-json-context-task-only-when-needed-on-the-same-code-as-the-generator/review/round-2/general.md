# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 3ef7ca791503dfe90636af9ea6ab26c02008326a..07221bd3252805dcef66f1b05c232deb2a0d47aa
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:64

Violation, resolved. NURU_H010 was reported falsely in design-time builds because the context file was left out of that compilation. _IncludeNuruJsonContext now runs in design-time builds and adds the file when it exists, GenerateNuruJsonContext is skipped there by its own condition, and the generator does not report H010 when DesignTimeBuild is true. generator-60 checks both the targets file and the generator. The way the flag reaches the generator causes a separate defect, recorded as M4.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/668-run-the-json-context-task-only-when-needed-on-the-same-code-as-the-generator/work.md:49

Opportunity, resolved. The recorded validation did not cover the reach of the change. How to validate now records a runfile cache clear, the multi-file CI assembly compiled with JARIBU_MULTI (2,505 cases, 2,496 passed, 6 skipped, 3 failed because zsh was absent, and those 3 passed in a rerun with zsh), and verify-samples building all 68 samples.

### M3 — Severity: nit — Status: fixed

- Location: changelog.md:11

Opportunity, resolved. Unreleased now has an Added entry for NURU_H010 that names the warnings-as-errors effect, and a Fixed entry covering skipped unchanged builds and extraction errors that now fail the build.

### M4 — Severity: bug — Status: open

- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:26

Violation. Exposing DesignTimeBuild as a CompilerVisibleProperty makes the compiler run again after every design-time build. Trigger (produced): a project that imports these targets is open in an editor that runs design-time builds into the same obj folder, and is then built from the command line. The SDK writes every CompilerVisibleProperty into obj/.../<project>.GeneratedMSBuildEditorConfig.editorconfig, which both build kinds share and which is a CoreCompile input. The value is 'true' in a design-time build and empty in a regular one, so the file is rewritten each way and CoreCompile is out of date. Impact: the first regular build after each design-time build recompiles with no source change, which breaks the RR-package-01 goal that an unchanged build skips the compiler. The fix for M1 introduced this. Targeted check, run to confirm this one suspicion: a minimal SDK project in a temporary folder, built with 'dotnet build', then 'dotnet msbuild -t:Compile -p:DesignTimeBuild=true -p:SkipCompilerExecution=true -p:ProvideCommandLineArgs=true', then 'dotnet build' again on SDK 11.0.101. With the property, the last build ran csc. Without it, CoreCompile was skipped. Fix: remove the CompilerVisibleProperty item, the AnalyzerConfigOptionsProvider input and the isDesignTimeBuild parameter, and suppress the warning in the targets file with a PropertyGroup conditioned on DesignTimeBuild being true that sets NoWarn to $(NoWarn);NURU_H010. Roslyn applies NoWarn to generator diagnostics, and the same check with that NoWarn kept CoreCompile skipped. I did not run the suppression against the real generator, so the fix pass should confirm it. Then update the two design-time checks in generator-60 to match. Recurrence: a test that runs a regular build, a design-time build and a second regular build of one SDK project, and asserts that the last one skips CoreCompile.

## Reviewer notes

I reviewed the delta from 1dc76ac5d to 07221bd32: the targets file, the generator's new design-time input, the two new design-time checks in generator-60, the changelog entries and the updated Results record. I also read the importers of the targets file and the SDK target that writes compiler-visible properties. M1, M2 and M3 are fixed. The target conditions are right: MSBuild does not run a target's dependencies when its condition is false, so a design-time build writes no stamp, inputs or context file, and it still picks up an existing context. generator-60 stays excluded from the multi-file assembly and is in the standalone test list, so CI runs the new checks. One new bug, M4, is open: passing DesignTimeBuild to the generator as a compiler-visible property changes a compiler input file shared with regular builds, so the compiler reruns after each design-time build. A targeted check outside the repo reproduced it and showed that a NoWarn in the targets file avoids it. The restatement still matches the task, so there is no misread.
