# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7bdfcd8538c0796268b95c7c9cea80370368beaf..3ef7ca791503dfe90636af9ea6ab26c02008326a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:57

Violation. NURU_H010 is reported falsely in design-time builds. Trigger (produced): any project with a JSON-returning route opened in an IDE or another design-time project load. _IncludeNuruJsonContext is skipped when DesignTimeBuild is true, so NuruUserTypesJsonContext.g.cs never enters that compilation, even when an earlier build already wrote it to obj. GetRegisteredJsonResults (nuru-generator.model.cs:146) then returns an empty set, and every JSON route gets a warning telling the user to check that TimeWarp.Nuru.Build ran, although the real build is correct. The design-time exclusion is older than this change; the user-facing warning that depends on the file is new. Impact: a correct project shows a false warning on each JSON route, which hides the real case the diagnostic exists for. Found by reading the target condition and the generator; not reproduced in an editor. Fix: keep generation out of design-time builds, but still set the _NuruContext path and add the existing file to Compile when it exists. For a project that has never been built, do not report H010 during a design-time build, for example by exposing DesignTimeBuild as a CompilerVisibleProperty. Recurrence: a test that evaluates the targets with DesignTimeBuild=true and an existing context file, and asserts the file is in Compile. The targets file has no automated test today.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/668-run-the-json-context-task-only-when-needed-on-the-same-code-as-the-generator/work.md:33

Opportunity. The recorded validation does not cover the reach of the change. Trigger (produced): the edited targets file is imported by tests/Directory.Build.targets, samples/Directory.Build.targets and timewarp-nuru-search, and NURU_H010 is a new generator warning. Tests and samples set TreatWarningsAsErrors, so any result type the task and the generator name differently now fails those builds. Results record a Release build, one test file (generator-60) and one temporary sample. generator-60 is excluded from the multi-file CI assembly, so that assembly, which now also parses with JARIBU_MULTI defined, has no recorded run. Neither does verify-samples. Impact: a false H010 or a changed extraction result in an existing test or sample would first appear in CI. Fix: run the CI test assembly and verify-samples after clearing the runfile cache, and record both results under How to validate.

### M3 — Severity: nit — Status: open

- Location: changelog.md:10

Opportunity. The Unreleased section has no entry for this change. Trigger (produced): a package consumer that treats warnings as errors can now fail on NURU_H010, and an unexpected extraction error that was previously swallowed now fails the build. Recent new warnings such as NURU_I001, NURU_I002, NURU_A003 and NURU_T001 each have an Unreleased entry. Impact: consumers upgrade without notice of either behavior. Fix: add an Added entry for NURU_H010 that names the warnings-as-errors effect, and a Fixed entry saying unchanged builds skip JSON context generation and recompilation and that unexpected extraction errors now fail the build. Recurrence: an audit check that every new id in AnalyzerReleases.Unshipped.md appears in the changelog (proposed, not existing).

## Reviewer notes

I reviewed the MSBuild targets, the JSON context task and its extraction code, the shared AppExtractor entry point, the new NURU_H010 diagnostic, the changes to generator-60, and the recorded results.

Discovery: the task and the generator now share BuildLocator, AppExtractor.ExtractFromBuildCall and HandlerInvokerEmitter.GetJsonResultType. This removes the separate method scan and the duplicate list of types that print raw. Problem pairs, renderers, enums and anonymous results are handled by the same strategy that writes the output. Registered type names compare correctly for nullable reference types, because the display format on both sides omits the annotation.

Incremental build: the inputs file tracks source membership, constants, language version and references. A failed run leaves the old stamp, so the task runs again. A deleted context file clears the stamp. FileWrites covers all three files. The packaged build folder contains both DLLs named in Inputs. I suspected that WriteLinesToFile would leave an identical stamp untouched and tested only that task in a temporary project outside the repo; the timestamp is updated, so the target can become up to date again after an edit.

Failure handling: broad catches are gone, only unreadable files and references are still skipped, and the open question Q1 is resolved as the task asked. Interpreter errors are still turned into diagnostics that the generator reports.

Conclusion: both done-when points are met for normal builds. The new diagnostic is wrong in design-time builds (M1), the recorded runs are narrower than the change (M2), and the changelog is missing an entry (M3).
