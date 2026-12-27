# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d1bb0558de235c81854c248309d7d952a325ccb2..052bab10f6e79b3f8632f00319101e738c37bdf8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-nuru-tests/devcli/workflow-03-stage-spans.cs:44

Violation. The new test breaks the CI multi-mode test build. Trigger (produced): any run of tests/ci-tests/run-ci-tests.cs, which `dev test` uses for its all and multi phases. tests/ci-tests/Directory.Build.props globs ../timewarp-nuru-tests/**/*.cs, so workflow-03-stage-spans.cs is compiled into the JARIBU_MULTI assembly. That props file lists DevCli service files one by one and does not include services/workflow-stage-span.cs, the only file that defines WorkflowStageSpan. Only tests/timewarp-nuru-tests/devcli/Directory.Build.props:93 includes it, and that applies to standalone runs, which is why the recorded standalone run passed. Impact: the CI assembly cannot resolve WorkflowStageSpan, so no multi-mode test can run. Checked with one targeted command, `dotnet build tests/ci-tests/run-ci-tests.cs -getItem:Compile` (evaluation only, no build), because the helper seemed to be missing from the CI assembly: the output lists workflow-03-stage-spans.cs and tag-assertion.cs but not workflow-stage-span.cs. The compile error itself was not observed. Fix: add <Compile Include="$(SourceDirectory)timewarp-nuru-devcli/content/any/services/workflow-stage-span.cs" /> to the DevCli service list in tests/ci-tests/Directory.Build.props. The helper has no NuruRoute, so it does not need to be excluded or run standalone only. Then run the multi-mode phase and record the result in work.md under Results and How to validate, which currently cover only the standalone run. Recurrence: the CI assembly build already catches this; a new test in a globbed folder needs a recorded multi-mode run.

### M2 — Severity: nit — Status: open

- Location: tools/dev-cli/global-usings.cs:14

Opportunity. Deleting analyze-command.cs leaves two unused global usings. Trigger (produced): `global using System.Xml.Linq;` at tools/dev-cli/global-usings.cs:14 and `<Using Include="System.Xml.Linq" />` at tools/dev-cli/Directory.Build.props:38. The deleted command was the only code in the dev CLI that used XDocument or XElement unqualified; the shared DevCli content writes System.Xml.Linq.XElement in full. Impact: leftover imports for a removed command, no behavior change. Fix: delete both lines, then run dev self-install once, because the solution build does not compile tools/dev-cli. Recurrence: none worth adding.

## Reviewer notes

Reviewed the full diff against the task and the implementer's restated goal, which match.

RR-ci-tool-03: the clean option and its Debug clean step are gone from build-command.cs. The workflow still runs CleanCommand as its own stage, and nothing in the repository passes --clean to dev build. The line in source/timewarp-nuru-devcli/readme.md that mentions `dev build --clean` is migration advice for repos switching commands and is still correct.

RR-ci-tool-05: analyze-command.cs and .config/dotnet-tools.json are gone. No workflow, script or runfile restores or calls the four tools, and the Roslynator analyzers still run through package references in the root Directory.Build.props. Two global usings are left over (M2).

RR-ci-tool-13: the telemetry-proof folder, its Compile Remove line and its suppression-baseline entry are gone. I compared the proof's assertions with the tests that remain. The new test checks stage parenting, ci.mode, ci.stage, Ok and Error status, error.type, the empty status description, the exact tag count and ProcessorCount. telemetry-05 covers TRACEPARENT joining, malformed parents and error.type without a message. telemetry-04 covers OTLP export of the command span. The proof's checks that an unset endpoint exports nothing and that the published bin/dev exports correctly have no direct replacement that I found. The task made replacement tests optional and named only the span helpers, so this is not a finding.

The new test filters activities by parent, so other tests on the same activity source cannot disturb it. Its wiring into the CI assembly is incomplete: the test is globbed in and its helper is not (M1). The recorded results do not include a multi-mode run, which would have shown this.

Conclusion: the deletions are sound; M1 must be fixed before merge.
