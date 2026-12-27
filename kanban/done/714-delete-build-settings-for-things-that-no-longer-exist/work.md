## Session

- Implementation on 2026-12-27 in the task 714 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:42:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ac156347-6588-45bf-b16a-c8729a22c9ec, max-turns 80, artifacts verdict.json — 2026-12-27T13:44:01Z

## Goal (implementer restatement)

Delete build settings for things that no longer exist.

- RR-package-11: Build files describe projects and settings that no longer exist.
- Confirm first. Use only the rows of the table in `reverify/1-opus-2591b6ec-7e51-44a7-af66-86f1963d10f1.md`.
- Delete the unused `UseNewGen` compiler-visible property.
- Delete `RepositoryName`, `SolutionFile`, `TestsDirectory`, `BenchmarksDirectory` and `ScriptsDirectory` from `msbuild/repository.props`.
- Delete the Nuru and parsing friend grants for projects that no longer exist.
- Delete the analyzer exclusion for the missing folder and correct the target framework comment to net11.0.
- Delete the packing setup in `timewarp-nuru-build.csproj` where `IsPackable` is false.
- Delete the two nonexistent projects from `timewarp-nuru.slnx`.
- Correct the two targets comments. Only `timewarp-nuru-build` and what it references must not import the targets.
- Delete the diagnostic IDs with no source, the missing path and three duplicate settings in `.editorconfig`.
- Check each place against the current code, record any dropped part, change only what this card names and stop before a release.

## Review

- Round 1: Done

## Notes

- Checked all eight RR-package-11 rows against the claim. No generator reads `UseNewGen`. The sequential runner only prints that it ignores the flag. The five repository properties have no readers.
- The REPL, sandbox and sample projects, analyzer reference folder, debug diagnostic definitions and Roslynator guide path are absent. All three duplicate editor settings were in the same C# section. Kept the effective values.
- The analyzer inherits net11.0. Samples, tests and search import the JSON targets. The comments now explain the bootstrap constraint in C6. The archived review and withdrawn rows are unchanged.
- Kept `CopyLocalLockFileAssemblies` from the cited packing block. It populates the output directory that `timewarp-nuru.csproj` reads to pack the task and its dependencies. Only the build project's own packing setup is unused.
- The initial restore caught a displaced solution folder closing tag. Restored the tag and verified the XML before rebuilding.

## Results

Removed obsolete build properties, friend grants, project references in solution comments, analyzer exclusions and editor settings. Removed unused packing rules from the non-packable build task while preserving the DLLs shipped by TimeWarp.Nuru. Updated the analyzer framework comment and documented which projects must avoid importing the JSON targets during bootstrap.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed at 19c958cde. Outcome: clean.
- Findings: 0 bugs, 0 suggestions, 0 nits. None open, none wontfix.
- The goal restatement matches the task. All eight table rows are done, and the withdrawn rows are untouched.
- Files: `review/review-framework.md`, `review/round-1/`.

### How to validate

- Smoke — Run `./bin/dev build` and inspect the resulting TimeWarp.Nuru package under `artifacts/packages`.
- Expect — Restore and build succeed, including search. All 11 DLLs listed by the main project for `build/net11.0` are present.
- `./bin/dev build` passed after the solution correction with zero warnings and errors.
- Python XML and ZIP checks passed for all edited XML files and all 11 expected package entries.
- No targeted test files apply. Only build configuration and comments changed.
- `ganda repo audit --fix` passed with 47 checks passed, 0 failed and 3 warnings reported. The output noted other live tasks, a task store read failure and 101 unmatched written paths.
