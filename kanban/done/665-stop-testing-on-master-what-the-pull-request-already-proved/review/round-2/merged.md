# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 34bfb6c698d9c9c0bfc068ffacfb6118bd1677c9..f7e010d6d3c275974ba0bbe5208b3fa3ea391676
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/green-key-ledger.cs:228

Opportunity. The lookup result travelled as the strings hit, miss, excluded and error, and code branched on them. Fixed in 370bcec6e: the closed enum LookupResult is used in ObserveCoreAsync, GreenKeyObservation.EarlierLookupResult, FormatActed, FormatPipelineEnd and WriteOutputsAsync. Text is produced only by GreenKeyLog.LookupResultName, and FinishFromEnvironment parses GREEN_KEY_EARLIER once, with a missing, empty or unknown value as Error. The emitted text is unchanged. The test Lookup_results_round_trip_through_workflow_text_and_unknown_values_mean_error covers the text, the parse and false_skip.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/green-key-log.cs:10

Opportunity. Two Design regions described code this change had removed or replaced, and the carry probe limit was a bare 8. Fixed in 370bcec6e: green-key-log.cs now describes what PipelineFor returns for cancellation, a failed carry and a failed stage. green-key-skip.cs now maps PackageProbe Live, None and Unknown to Skip, PackOnly and Full. CarryRunLimit names the unchanged limit of 8. Each sentence was checked against the method it describes.

## Reviewer summary

I reviewed the round 1 fix pass (commit 370bcec6e, branch head f7e010d6d) against the card and the implementer restatement. Both earlier findings are fixed, I found no new ones, and the review is clean.

- M1: the lookup result is now a closed enum, LookupResult (Error, Hit, Miss, Excluded). It stays typed from the lookup through the decision line, the false_skip flag and the finish step. It becomes text only in the log line and the workflow output, and GREEN_KEY_EARLIER is parsed once. The emitted words are unchanged, and a new test covers each word plus missing, empty and unknown input.
- M2: both Design regions now match the code, and the carry probe limit has its name, CarryRunLimit, back at the same value of 8.

The restatement still matches the task, so there is no misread to record. I ran no build, test or audit. The recorded Results cover this change: build passed, all 20 rule tests passed, and the audit had zero failures. I added the review disposition to Results in work.md and left it unstaged for the host.

Two things to know: the branch is 11 commits behind master, and the first proof on a real master push comes only after merge.
