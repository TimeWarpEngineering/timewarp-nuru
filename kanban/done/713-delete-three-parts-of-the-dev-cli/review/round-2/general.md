# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 052bab10f6e79b3f8632f00319101e738c37bdf8..3386ad446bd1f44ef0ecbedc83b26de011e813cd
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/ci-tests/Directory.Build.props:240

Violation, fixed in 263ca39fe. The new test workflow-03-stage-spans.cs was compiled into the shared CI test assembly without workflow-stage-span.cs, the only file that defines WorkflowStageSpan. Trigger (produced): any multi-mode run of tests/ci-tests/run-ci-tests.cs. Impact: the CI assembly could not resolve the type. Fix applied: tests/ci-tests/Directory.Build.props:240 now includes the helper, once. Checked with one targeted command, `dotnet build tests/ci-tests/run-ci-tests.cs -getItem:Compile` (evaluation only, no build), to confirm the helper reaches the CI assembly: the output lists both the test and the helper. work.md now records a multi-mode run with 2,414 passed, 5 skipped and 0 failed. Recurrence: the CI assembly build catches a missing helper.

### M2 — Severity: nit — Status: fixed

- Location: tools/dev-cli/global-usings.cs:14

Opportunity, fixed in 263ca39fe. Deleting analyze-command.cs left two unused System.Xml.Linq imports, in tools/dev-cli/global-usings.cs and tools/dev-cli/Directory.Build.props. Fix applied: both lines are deleted. A search of tools/dev-cli and the shared DevCli content finds only fully qualified System.Xml.Linq uses, so nothing depended on the imports. work.md records that self-install passed after the removal. Recurrence: none worth adding.

## Reviewer notes

Reviewed the changes since round 1: commit 263ca39fe, which edits three product or test files and work.md, and the kanban commits around it.

M1: the CI props file now includes workflow-stage-span.cs in its DevCli service list. The evaluated compile list for the CI assembly shows the test and the helper together. The helper defines no NuruRoute, so it adds no endpoint to the shared assembly. The test keeps only activities whose parent is its own workflow activity, so other tests on the same activity source cannot add to its list. The recorded multi-mode run passed.

M2: both XML imports are gone. The remaining XML code in the shared DevCli services writes the full type names, so it does not need them. The recorded self-install passed, which matters because the solution build does not compile tools/dev-cli.

The fix pass weakened no test and suppressed no check. No code, workflow or script outside the kanban folder still refers to the deleted command file, tool manifest or telemetry proof. The search matches left are an unrelated sample command with the same name, the guide that describes it, and a general note in the conventions document about where dotnet creates a tool manifest.

The Results and How to validate sections now cover the change, including the multi-mode run that round 1 found missing. The restated goal still matches the task. Conclusion: clean, no open findings.
