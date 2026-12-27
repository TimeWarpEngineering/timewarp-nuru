# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7525eb6f904d8827cd208a5b8bc61c6bba5c3c74..34bfb6c698d9c9c0bfc068ffacfb6118bd1677c9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/services/green-key-ledger.cs:233

Opportunity. The lookup result still travels as a string, so the RR-ci-tool-09 fix is only half done. The card says to make the lookup result a closed enum and turn values into text only where the log line is written. The new LookupStatus enum covers the API call status (ok, failed, unavailable). The result itself is still the text "hit", "miss", "excluded" or "error": it is assigned in green-key-ledger.cs:233-248, stored in GreenKeyObservation.Earlier (:397), and compared with "hit" for branching in green-key-log.cs:149 (FormatActed) and :243 (false_skip). The review evidence behind the card (ci-tool boundary file, RR-ci-tool-09) names these strings as the reason RR-ci-tool-01 went unnoticed. Trigger (produced): every observation takes this path. Impact: no wrong output today, but a misspelled or new value compiles and silently changes the decision line or the false_skip flag; in FormatActed the string also repeats what greenKeyMarker already says. Fix: add a closed enum (Hit, Miss, Excluded, Error) for this value, use it in ObserveCoreAsync, GreenKeyObservation, FormatActed and FormatPipelineEnd, and convert it to text only in the log formatters and WriteOutputsAsync. Parse GREEN_KEY_EARLIER once in FinishFromEnvironment, with an empty or unknown value as Error. Keep the emitted text unchanged. Recurrence: the enum type, plus a rules test for the text and the parse.

### M2 — Severity: nit — Status: open

- Location: tools/dev-cli/services/green-key-log.cs:11

Opportunity. Two Design regions describe code this change removed or replaced. (1) green-key-log.cs:11-12 says any pipeline value the end line does not accept becomes Failed. That was NormalizePipeline, which this change deleted; FormatPipelineEnd now prints any value it is given. (2) green-key-skip.cs:14 says "On a master push, carried true is Skip and false is PackOnly", but the bool is now PackageProbe, where Live is Skip, None is PackOnly and Unknown is Full. Trigger (produced): anyone reading these files. Impact: Design regions count as intent evidence, so a stale one misleads the next change; the two-state wording hides the failed-probe case that this task had to keep. Fix: reword both sentences to match PipelineFor and PackageProbe. In the same edit, give the bare 8 in FindCarryAsync (green-key-skip.cs:118) a named constant again, because the Design text at :11 refers to it as the probe limit and the change dropped CarryRunLimit. Recurrence: none beyond review; Design prose is not machine-checked.

## Reviewer notes

Reviewed the full diff of the green-key services and the rules test, the callers in workflow-command.cs and workflow-command.green-key.cs, the consumers in .github/workflows/workflow.yml, and the source findings in the task 643 repository review.

RR-ci-tool-01: correct. PredictAsync and its string decision are gone, and ObserveCoreAsync takes the kind only from GreenKeySkip.RunKind. An empty candidate list gives PackageProbe.None and pack-only; Unknown gives Full. A failed marker lookup is still a miss, so it also runs in full. The workflow maps pack-only to the build leg, and the ci job still uploads Packages-* from it. The new test Master_push_after_green_pull_request_packs_without_testing covers the done-when case from artifact row to run kind.

RR-ci-tool-07: correct. Marker rows and package artifacts need equal repository_id and head_repository_id, and missing ids are rejected. The package probe also checks that the run event is push, because the artifact's workflow_run omits the event. One targeted check was run, read-only gh api calls on the artifact list and on run 52044481207, because absent ids in the live response would have rejected every marker. The ids are present and equal on live markers and packages, and the run event is push.

RR-ci-tool-09: the confirm-first check is recorded in work.md, and GreenKeyShadow, StoreAvailable, carryArtifact and both environment reads are removed. NormalizePipeline went too, which is right because its only production caller was the removed GREEN_KEY_PIPELINE read, and the workflow always sets GREEN_KEY_RUN. The closed-enum part is incomplete (M1), and two Design regions are stale (M2).

No assertion was weakened: the removed test lines covered deleted code, and the package and fork cases gained coverage. The Results record covers the change. Conclusion: no behavior bug found; two small open findings need a fix pass.
