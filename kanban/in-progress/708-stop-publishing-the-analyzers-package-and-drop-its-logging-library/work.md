## Goal (implementer restatement)

- Stop publishing the Analyzers package, and drop its logging library.
- RR-package-07. Set IsPackable to false and delete the packing items. TimeWarp.Nuru already carries the DLL.
- Update the example in source/timewarp-nuru-devcli/readme.md that names the package.
- Unlisting the published versions is a separate manual step.
- RR-package-09. Delete the packed logging DLL, AnalyzerDependencyTfm, the two package references with their NU1510 exceptions, the layout entry, and the three suppressions.
- Make CS8785 an error in tests.
- Give the comment in nupkg-layout-check.cs another example.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

- Merge origin/master first (the host owns integration in this walk).
- Put the package update in a commit of its own before the packaging change (see Resume for the existing commit).
- Resume with TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.19, TimeWarp.SourceGenerators 1.0.0-beta.24 and TimeWarp.Terminal 2.0.0-beta.11.
- Check source, tools, tests, runfiles and samples for old run, gh, download, tool separator and excluded_files usage.
- Make shipped DevCLI content work with and require Amuru beta.19.
- Run self-install, build, tests and audit.

- M1. Compile DevCli content with the central SourceGenerators pin and verify the consumer check.
- M2. Document analyzer package retirement and the DevCli dependency minimums.
- Merge origin/master into the task branch, resolve each conflict so both changes stand, and run the tests that cover those files.

- Fix the colored output and terminal injection samples for Terminal beta.11.
- Distinguish failed capability search from a missing tool with Amuru beta.19.

- M3. Check NotFound before exit status for openssl, gh, doctor, capabilities and green-key lookups.
- Test VerifierUnavailable, GhUnavailable, the install-gh message and a null doctor result.
- M4. Replace removed CSS color examples and claims with the samples’ ANSI colors.

- Check for new callers of the old Amuru API (WithFile, WithProject, string run ids) after the coordinator’s resume.
- Keep both sides’ intent. The host handles integration, CI and merge.

## Session

Verified the current pack items and warning settings. The main project is source/timewarp-nuru/timewarp-nuru.csproj. Keep the decompiler output copy because the main package reads it from the analyzer build.

Removed the unused central version for the two deleted references. Test apps disable blanket warning promotion, so they explicitly promote CS8785. Two packaging fixtures failed compilation with TWA0023. Renamed only the lambda parameters in those tests and reran both.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-27T13:26:40Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:47:25Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session aeef1289-183f-4eaa-ada5-fb039562f0c9, max-turns 120, artifacts verdict.json — 2026-12-27T13:49:56Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:53:05Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:03:44Z
- Conflict: verify found origin/master (4c4150631) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T13:53:09Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:14:26Z
- Conflict: ci found origin/master (942af4d57) conflicting in tools/dev-cli/endpoints/build-command.cs; implement merges that commit and resolves (try 2 of 2) — 2026-12-27T14:05:56Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:35:52Z
- Implement oracle: implement-fix-5 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:48:38Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), audit deferred to verify — 2026-12-27T14:56:04Z
- Implement oracle: implement-fix-6 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T15:08:09Z
- Conflict: verify found origin/master (a0e8fc663) conflicting in tests/scripts/run-all-tests.cs, tests/scripts/run-nuru-tests.cs, tests/scripts/run-repl-tests.cs, tests/scripts/run-tests-sequential.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T14:56:10Z

### Resume 2026-12-27

The earlier commit eef71d2a3 already contains the package updates and packaging changes. Preserved the published history and made the compatibility fixes separately. The implement oracle prohibits merging master. The host handles integration. The first audit failed at verify-build on the old API calls. No excluded_files setting or extra tool separator remained. The WithProject calls belong to other builders.

### PR 536 resume

The remote head ff1dbd94f conflicted only in work.md. The local resume commits through af0aa2063 reconcile that file. No product file changed since 5be127760, so the recorded build and focused tests below still apply.

## Results

TimeWarp.Nuru now ships the analyzer and its decompiler without the unused logging DLL. The analyzer project no longer produces a separate package, and generator failures surface as errors in tests. DevCLI and the test runners use Amuru beta.19 file targets, verbosity values and numeric run IDs. The DevCli consumer check follows the central SourceGenerators pin. The changelog and migration notes list the new DevCli minimums. Capability search uses Amuru’s NotFound flag for missing tools, and both fluent color samples use the Terminal beta.11 ANSI palette. Missing tools now produce installation guidance or an unavailable result in DevCli, and the terminal guide uses the same ANSI colors as the samples. Existing analyzer package versions still need manual unlisting.

### How to validate

- Smoke with `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build`. Both passed. Consolidated the verbosity variable after a TWA0023 warning during self-install.
- Expect no standalone analyzer package. Verified the Release Nuru archive has only TimeWarp.Nuru.Analyzers.dll and ICSharpCode.Decompiler.dll in analyzers/dotnet/cs and no logging abstractions DLL. Verified the DevCLI nuspec requires both Amuru packages at 3.0.0-beta.19 and its packed runner uses RunTarget.File.
- Ran `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-{02,04}*.cs tests/timewarp-nuru-tests/devcli/{dev-test-01*,dev-test-02*,release-04*,nupkg-layout-*,packable-projects-02*}.cs` serially.
- tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs passed.
- tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs passed.
- tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs passed.
- tests/timewarp-nuru-tests/devcli/nupkg-layout-01-check.cs passed.
- tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs passed.
- tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs passed.
- tests/timewarp-nuru-tests/devcli/packable-projects-02-derivation-fixture.cs passed.
- tests/ci-standalone/run-standalone-tests.cs is a suite runner without a standalone Jaribu guard. CI runs the suite.
- tests/ci-tests/run-ci-tests.cs is a suite runner without a standalone Jaribu guard. CI runs the suite.
- tests/scripts/run-all-tests.cs is a suite runner without a standalone Jaribu guard. CI runs the suite.
- tests/scripts/run-nuru-tests.cs is a suite runner without a standalone Jaribu guard. CI runs the suite.
- tests/scripts/run-repl-tests.cs is a suite runner without a standalone Jaribu guard. CI runs the suite.
- tests/scripts/run-tests-sequential.cs is a suite runner without a standalone Jaribu guard. CI runs the suite.
- Reran `./bin/dev test tests/timewarp-nuru-mcphost-tests/mcphost-{02,04}*.cs` after fixing TWA0023 lambda names.
- tests/timewarp-nuru-mcphost-tests/mcphost-02-calculator-parity.cs passed.
- tests/timewarp-nuru-mcphost-tests/mcphost-04-schema-fidelity.cs passed.
- `ganda repo audit --fix` passed with 47 passes, zero failures and three notices covering other live tasks, a task store read and unmatched written paths.

#### Round 1 fixes

- M1. Smoke with `./bin/dev build` (passed), then `dotnet msbuild tests/devcli-consumer-check/devcli-consumer-check.csproj -restore -t:Build -clp:Summary` (passed with zero warnings and errors). This compile-only project has no standalone Jaribu test. Expect `TimeWarp.SourceGenerators/1.0.0-beta.24` in its restored project.assets.json, confirmed.
- M2. Checked the Unreleased entries and the NU1605 guidance against Directory.Packages.props. Expect both Amuru packages at 3.0.0-beta.19 and Terminal at 2.0.0-beta.11. The Removed entry explains how to drop the standalone analyzer reference.
- `ganda repo audit --fix` passed with 47 passes, zero failures and three notices about task 713, a task store read failure and unmatched paths.

#### Verify conflict fix

- Smoke with `./bin/dev build` (passed) and `./bin/dev test tests/timewarp-nuru-tests/devcli/{green-key-01-rules,pull-request-build-01-classifier}.cs` (both passed).
- tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs passed.
- tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs passed.
- Expect the changelog from 4c4150631 plus the two task 708 entries. Confirmed byte-for-byte after excluding those two lines. The task branch's work log retained the earlier session and added the review and fix records.
- `ganda repo audit --fix` passed with 48 passes and zero failures. Warnings covered one unreadable task record and 101 unmatched paths.

#### Follow-up integration with 597d7a7ec

- Master advanced during validation. Kept its .NET 11 comment and reference-only cleanup alongside the non-packable analyzer project.
- Smoke with `./bin/dev build` (passed) and `./bin/dev test tests/timewarp-nuru-tests/devcli/{nupkg-layout-*,packable-projects-02*}.cs` (four passed). Expect package layout and packable project discovery to agree with the project files.
- tests/timewarp-nuru-tests/devcli/nupkg-layout-01-check.cs passed.
- tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs passed.
- tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs passed.
- tests/timewarp-nuru-tests/devcli/packable-projects-02-derivation-fixture.cs passed.
- `ganda repo audit --fix` passed with 48 passes and zero failures. Warnings covered one unreadable task record and 101 unmatched paths.

#### CI conflict with 942af4d57

Merged origin/master into the task branch. Kept the removal of the clean option and passed Amuru's typed verbosity to the project builds.

- Smoke with `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build`. Both passed. Expect only `--verbose` on build, confirmed with `./bin/dev --capabilities`.
- Ran `./bin/dev test tests/timewarp-nuru-tests/devcli/{dev-test-02-endpoint,workflow-03-stage-spans}.cs`.
- tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs passed all eight tests including Release and verbosity in the shipped DevCli.
- tests/timewarp-nuru-tests/devcli/workflow-03-stage-spans.cs passed its workflow stage test.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable task record and 101 unmatched paths.

#### CI run 52121402281

Reproduced exit 255 with an empty PATH. Amuru beta.19 reports a missing executable in the command result. The old exception handler never ran. Terminal beta.11 removed the CSS color names used by both samples.

- Smoke with `./bin/dev build`. Passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-search-tests/search-05-search-query-output.cs` passed all four tests. Expect exit 1 and installation guidance for a missing tool and the tool’s own stderr when it runs and fails.
- `dotnet run --file samples/fluent/06-testing/fluent-testing-colored-output.cs` passed all assertions, including the bright ANSI palette.
- `dotnet run --file samples/fluent/06-testing/fluent-testing-terminal-injection.cs` passed all assertions, including WithStyle.
- `ganda repo audit --fix` passed 47 checks with zero failures. Three notices covered live task 716, an unreadable task record and 101 unmatched paths.

#### Round 4 fixes

- Smoke with `dotnet run --file tools/dev-cli/dev.cs -- self-install`. Passed after correcting three RCS1146 warnings.
- `./bin/dev build` passed with zero warnings and errors.
- Ran `./bin/dev test tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs tests/timewarp-nuru-search-tests/search-05-search-query-output.cs` serially.
- `tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs` passed all 10 tests. With an empty PATH, expect VerifierUnavailable, GhUnavailable, the install-gh message and a null doctor result.
- `tests/timewarp-nuru-search-tests/search-05-search-query-output.cs` passed all four tests. Expect separate messages for a missing tool and a command that exits unsuccessfully.
- Compared the terminal guide to the colored output and terminal injection samples. The guide now uses BrightBlue, Cyan and Magenta.
- `ganda repo audit --fix` passed 47 checks with zero failures. Three notices covered other live tasks, one unreadable task record and 101 unmatched paths.

### Review

- Round 1 (effort 2, roster general) reviewed d5bdda817. It left two suggestions open for a fix pass: M1, the DevCli consumer check still pins SourceGenerators beta.23, and M2, the changelog and DevCli migration notes do not cover the change. Zero bugs, zero nits. No disposition yet.
- Round 2 (effort 3, roster general) reviewed the changes since round 1 up to 33a3fdacc, including both merges of master. M1 and M2 are fixed and there are no new findings. One targeted command, `dotnet build tests/devcli-consumer-check/devcli-consumer-check.csproj`, passed on the merged tree with zero warnings and errors. It was run because the recorded build of that project predates the merges.
- Round 3 (roster general) reviewed the changes since round 2 up to 7bfa7525d, which is the merge of master at 942af4d57. The one conflict, in `tools/dev-cli/endpoints/build-command.cs`, is resolved so both changes stand. M1 and M2 stay fixed and there are no new findings. No targeted command was run.
- Round 4 (roster general) reviewed the changes since round 3 up to 1449a1644, which is the fix for CI run 52121402281. Both CI failures are fixed. Two new findings are open. M3 (bug): other shipped code still expects an exception when a program is missing, so without openssl the attestation check now reports a bad signature. M4 (suggestion): the terminal guide and the feature overview still describe the CSS color names that Terminal beta.11 removed. No targeted command was run.
- Round 5 (effort 2, roster general) reviewed the changes since round 4 up to 742bfcd8c, which is the fix for M3 and M4. Both are fixed and there are no new findings. No targeted command was run.
- Round 6 (roster general) reviewed the changes since round 5 up to f1d4ab947, which is the merge of master at a0e8fc663. The deleted test scripts stay deleted, the branch's own product changes are otherwise the same as in round 5, and there are no new findings. One targeted command, `dotnet build tests/devcli-consumer-check/devcli-consumer-check.csproj`, passed with zero warnings and errors on SourceGenerators beta.24. It was run because master moved the green-key files into the shipped DevCli content, and the record does not name a build of that project after the merge.
- Disposition: clean after six rounds. Final counts are one bug fixed (M3), three suggestions fixed (M1, M2, M4), zero nits, zero open and zero wontfix. The rounds are in `review/round-1/` to `review/round-6/`, and the budget is in `review/review-framework.md`.
- Still to do before merge: CI run 52127705478 on 33f1f6044 was still running at the end of round 6. GitHub reported PR 536 as conflicting. The pushed head 33f1f6044 conflicts with master at b3597476f in this `work.md` only. The unpushed f1d4ab947 merges cleanly, so pushing it should clear the conflict. Master changed only kanban files after a0e8fc663.

#### PR 536 resume validation

- Smoke with `git merge-tree --write-tree --name-only HEAD origin/master`. The preview against 0980ae2fa completed without conflicts and kept the missing-tool check in the moved green-key-ledger-io.cs.
- Expect TimeWarp.Nuru.Tests as the test assembly name and warning promotion without a CS8785 exception. Both were present in the preview.
- Searched source, tools, tests, runfiles and samples in the preview. No WithFile calls remain. WithProject is used only by Build, Restore, Publish and MsBuild. The gh download takes the numeric DatabaseId.

- 2026-12-27T14:55:58Z — `ganda repo audit --fix` refused the older source-file-line-cap baseline. All nine errors were shrink-only entries removed on origin/master. The task has no line-cap baseline diff. 46 checks passed and three notices were reported. Verify must integrate the newer baseline and repeat the audit.
- During audit origin/master advanced to a0e8fc663. A second merge-tree preview found modify/delete conflicts for run-all-tests.cs, run-nuru-tests.cs, run-repl-tests.cs and run-tests-sequential.cs in tests/scripts. Commit 5920c9559 retired these runners. Keep the deletions during integration because this branch only migrated those scripts to the new API. No new obsolete calls appeared in the incoming changes.

#### Verify conflict fix against a0e8fc663

- Integrated origin/master into task 708. Kept task 717’s removal of the four obsolete scripts and retained the Amuru file targets in the active runners. Preserved the task branch’s additional validation notes.
- No retired script references remain in tests, tools, source or workflows. Checked source, tools, tests, runfiles and samples again for old Amuru run calls. No new callers were found.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build` passed.
- Smoke with `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-test-{01-session,02-endpoint}.cs`. Expect serial execution and a nonzero status on failure.
- `tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs` passed 13 tests.
- `tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs` passed 8 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures. Three notices covered other active tasks, an unreadable task record and 84 unmatched paths.

## Learnings

- Misread: the restatement left out two instructions from the resume note, to merge origin/master first and to put the package update in its own commit before the card's change. Commit eef71d2a3 holds both the package pins and the packaging change. The Session section explains why history was kept and why master was not merged. Product behavior is not affected.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Round 3: Done
- Round 4: Blocked — open M3, M4
- Round 5: Done
- Round 6: Done
