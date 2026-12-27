# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7525eb6f904d8827cd208a5b8bc61c6bba5c3c74..34bfb6c698d9c9c0bfc068ffacfb6118bd1677c9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/services/green-key-ledger.cs:233

Opportunity. The lookup result still travels as a string, so the RR-ci-tool-09 fix is only half done. The card says to make the lookup result a closed enum and turn values into text only where the log line is written. The new LookupStatus enum covers the API call status (ok, failed, unavailable). The result itself is still the text "hit", "miss", "excluded" or "error": it is assigned in green-key-ledger.cs:233-248, stored in GreenKeyObservation.Earlier (:397), and compared with "hit" for branching in green-key-log.cs:149 (FormatActed) and :243 (false_skip). The review evidence behind the card (ci-tool boundary file, RR-ci-tool-09) names these strings as the reason RR-ci-tool-01 went unnoticed. Trigger (produced): every observation takes this path. Impact: no wrong output today, but a misspelled or new value compiles and silently changes the decision line or the false_skip flag; in FormatActed the string also repeats what greenKeyMarker already says. Fix: add a closed enum (Hit, Miss, Excluded, Error) for this value, use it in ObserveCoreAsync, GreenKeyObservation, FormatActed and FormatPipelineEnd, and convert it to text only in the log formatters and WriteOutputsAsync. Parse GREEN_KEY_EARLIER once in FinishFromEnvironment, with an empty or unknown value as Error. Keep the emitted text unchanged. Recurrence: the enum type, plus a rules test for the text and the parse.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tools/dev-cli/services/green-key-log.cs:11

Opportunity. Two Design regions describe code this change removed or replaced. (1) green-key-log.cs:11-12 says any pipeline value the end line does not accept becomes Failed. That was NormalizePipeline, which this change deleted; FormatPipelineEnd now prints any value it is given. (2) green-key-skip.cs:14 says "On a master push, carried true is Skip and false is PackOnly", but the bool is now PackageProbe, where Live is Skip, None is PackOnly and Unknown is Full. Trigger (produced): anyone reading these files. Impact: Design regions count as intent evidence, so a stale one misleads the next change; the two-state wording hides the failed-probe case that this task had to keep. Fix: reword both sentences to match PipelineFor and PackageProbe. In the same edit, give the bare 8 in FindCarryAsync (green-key-skip.cs:118) a named constant again, because the Design text at :11 refers to it as the probe limit and the change dropped CarryRunLimit. Recurrence: none beyond review; Design prose is not machine-checked.

## Reviewer summary

I reviewed commit 34bfb6c69 against the card and the implementer restatement. The restatement matches the task, so there is no misread to record.

The main goal is met. A master push whose key has a green pull request marker now resolves to pack-only without probing, and the workflow turns that into the single build leg. A failed probe still gives a full run. Markers and packages need matching repository ids, and package reuse also needs a push run. The five unused parts named by RR-ci-tool-09 are gone.

Two findings are open and need a fix pass:
- M1 (suggestion): the lookup result still travels as the strings hit, miss, excluded and error, and code branches on them. The card asked for a closed enum with text only at the log line.
- M2 (nit): two Design regions describe code this change removed or replaced.

I ran no build, test or audit. The recorded Results cover the change: build passed, 19 rule tests passed, and the audit had zero failures. I made read-only GitHub API calls to check one suspected bug, that the artifact list might lack the repository ids and so reject every marker. The ids are present and equal on live markers and Packages artifacts, and run 52044481207 reports event push.

The first proof on a real master push comes only after merge.

## Reviewer detail

fix pass needed for open findings M1, M2
