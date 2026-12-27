# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 052bab10f6e79b3f8632f00319101e738c37bdf8..3386ad446bd1f44ef0ecbedc83b26de011e813cd
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-tests/Directory.Build.props:240

Violation, fixed in 263ca39fe. The new test workflow-03-stage-spans.cs was compiled into the shared CI test assembly without workflow-stage-span.cs, the only file that defines WorkflowStageSpan. Trigger (produced): any multi-mode run of tests/ci-tests/run-ci-tests.cs. Impact: the CI assembly could not resolve the type. Fix applied: tests/ci-tests/Directory.Build.props:240 now includes the helper, once. Checked with one targeted command, `dotnet build tests/ci-tests/run-ci-tests.cs -getItem:Compile` (evaluation only, no build), to confirm the helper reaches the CI assembly: the output lists both the test and the helper. work.md now records a multi-mode run with 2,414 passed, 5 skipped and 0 failed. Recurrence: the CI assembly build catches a missing helper.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/global-usings.cs:14

Opportunity, fixed in 263ca39fe. Deleting analyze-command.cs left two unused System.Xml.Linq imports, in tools/dev-cli/global-usings.cs and tools/dev-cli/Directory.Build.props. Fix applied: both lines are deleted. A search of tools/dev-cli and the shared DevCli content finds only fully qualified System.Xml.Linq uses, so nothing depended on the imports. work.md records that self-install passed after the removal. Recurrence: none worth adding.

## Reviewer summary

Round 2 review of task 713 at 3386ad446, covering the fix commit 263ca39fe. Both round 1 findings are fixed and I found no new ones, so the disposition is clean.

- M1 (bug): fixed. tests/ci-tests/Directory.Build.props now compiles workflow-stage-span.cs into the shared CI test assembly, next to the test that uses it. work.md records a multi-mode run with 2,414 passed, 5 skipped and 0 failed.
- M2 (nit): fixed. Both System.Xml.Linq imports are gone from tools/dev-cli, no remaining dev CLI code needs them, and work.md records a successful self-install afterwards.

I did not run a build, test suite or audit; those results come from the implementer's record. I ran one targeted command to check M1, `dotnet build tests/ci-tests/run-ci-tests.cs -getItem:Compile`, which lists the files the CI assembly compiles without building it. It now lists both the test and its helper.

The recorded multi-mode run first failed three completion tests because Zsh was missing on that machine. The passing run used a local Zsh 5.9.2 wrapper. That is a machine setup gap and not caused by this change.

The implementer's restated goal matches the task, so there is no misread to record. I added the review disposition to Results in work.md and left it unstaged. My search found no open pull request for this branch, so there is no CI result yet. The branch was 29 commits behind master at the last local fetch, but master has no changes in the dev CLI, its shared source, its tests or the CI test folder since the branch point.
