# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d1bb0558de235c81854c248309d7d952a325ccb2..052bab10f6e79b3f8632f00319101e738c37bdf8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/workflow-03-stage-spans.cs:44

Violation. The new test breaks the CI multi-mode test build. Trigger (produced): any run of tests/ci-tests/run-ci-tests.cs, which `dev test` uses for its all and multi phases. tests/ci-tests/Directory.Build.props globs ../timewarp-nuru-tests/**/*.cs, so workflow-03-stage-spans.cs is compiled into the JARIBU_MULTI assembly. That props file lists DevCli service files one by one and does not include services/workflow-stage-span.cs, the only file that defines WorkflowStageSpan. Only tests/timewarp-nuru-tests/devcli/Directory.Build.props:93 includes it, and that applies to standalone runs, which is why the recorded standalone run passed. Impact: the CI assembly cannot resolve WorkflowStageSpan, so no multi-mode test can run. Checked with one targeted command, `dotnet build tests/ci-tests/run-ci-tests.cs -getItem:Compile` (evaluation only, no build), because the helper seemed to be missing from the CI assembly: the output lists workflow-03-stage-spans.cs and tag-assertion.cs but not workflow-stage-span.cs. The compile error itself was not observed. Fix: add <Compile Include="$(SourceDirectory)timewarp-nuru-devcli/content/any/services/workflow-stage-span.cs" /> to the DevCli service list in tests/ci-tests/Directory.Build.props. The helper has no NuruRoute, so it does not need to be excluded or run standalone only. Then run the multi-mode phase and record the result in work.md under Results and How to validate, which currently cover only the standalone run. Recurrence: the CI assembly build already catches this; a new test in a globbed folder needs a recorded multi-mode run.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tools/dev-cli/global-usings.cs:14

Opportunity. Deleting analyze-command.cs leaves two unused global usings. Trigger (produced): `global using System.Xml.Linq;` at tools/dev-cli/global-usings.cs:14 and `<Using Include="System.Xml.Linq" />` at tools/dev-cli/Directory.Build.props:38. The deleted command was the only code in the dev CLI that used XDocument or XElement unqualified; the shared DevCli content writes System.Xml.Linq.XElement in full. Impact: leftover imports for a removed command, no behavior change. Fix: delete both lines, then run dev self-install once, because the solution build does not compile tools/dev-cli. Recurrence: none worth adding.

## Reviewer summary

Round 1 review of task 713 at 052bab10f. The three deletions are correct and complete: `dev build --clean`, `dev analyze` with the tool manifest, and the telemetry-proof folder with its props exclude and suppression-baseline entry. No code, workflow or script still calls any of them. The implementer's restated goal matches the task, so there is no misread to record.

There are two open findings.
- M1 (bug): the new test workflow-03-stage-spans.cs is picked up by the shared CI test assembly, but the helper it tests, workflow-stage-span.cs, is not compiled there. The CI test build will fail with a missing-type error. The recorded results only cover running that file standalone, which uses a different props file and so hides the problem.
- M2 (nit): the deleted analyze command was the only user of two System.Xml.Linq global usings in the dev CLI.

I did not run a build, test suite or audit. I ran one targeted command to check M1: `dotnet build tests/ci-tests/run-ci-tests.cs -getItem:Compile`, which lists the files the CI assembly compiles without building it. It listed the new test and did not list the helper. I did not observe the compile error itself.

No pull request exists for this branch yet, so there is no CI result to check. The branch is 20 commits behind master; the only differences on master in the areas I compared (tools, the devcli source and tests, .config) are this task's own changes.

## Reviewer detail

fix pass needed for open findings M1, M2
