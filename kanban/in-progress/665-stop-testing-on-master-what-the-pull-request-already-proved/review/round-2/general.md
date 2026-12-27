# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 34bfb6c698d9c9c0bfc068ffacfb6118bd1677c9..f7e010d6d3c275974ba0bbe5208b3fa3ea391676
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/green-key-ledger.cs:228

Opportunity. The lookup result travelled as the strings hit, miss, excluded and error, and code branched on them. Fixed in 370bcec6e: the closed enum LookupResult is used in ObserveCoreAsync, GreenKeyObservation.EarlierLookupResult, FormatActed, FormatPipelineEnd and WriteOutputsAsync. Text is produced only by GreenKeyLog.LookupResultName, and FinishFromEnvironment parses GREEN_KEY_EARLIER once, with a missing, empty or unknown value as Error. The emitted text is unchanged. The test Lookup_results_round_trip_through_workflow_text_and_unknown_values_mean_error covers the text, the parse and false_skip.

### M2 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/green-key-log.cs:10

Opportunity. Two Design regions described code this change had removed or replaced, and the carry probe limit was a bare 8. Fixed in 370bcec6e: green-key-log.cs now describes what PipelineFor returns for cancellation, a failed carry and a failed stage. green-key-skip.cs now maps PackageProbe Live, None and Unknown to Skip, PackOnly and Full. CarryRunLimit names the unchanged limit of 8. Each sentence was checked against the method it describes.

## Reviewer notes

Reviewed the delta since round 1 (34bfb6c69..f7e010d6d): green-key-ledger.cs, green-key-ledger-io.cs, green-key-log.cs, green-key-skip.cs, the rules test and work.md.

M1: a search for the old Earlier member and the four literals found no remaining branch on the text. The remaining "hit" and "miss" strings in ObserveCoreAsync are decision reasons for the log line, not the lookup result. The enum default is Error, so an unset value cannot read as a hit. hit is now derived from LookupResult.Hit, which is set only when a marker was found, so the run kind decision is unchanged. In workflow.yml, GREEN_KEY_EARLIER comes only from the green_key_earlier output that WriteOutputsAsync writes, so the parser covers every value produced.

M2: the reworded Design text was compared with PipelineFor, RunKind and FindCarryAsync and matches them. The probe limit is still 8.

Tests: existing assertions changed only in argument type, none was loosened, and one test was added. The Results record covers the delta (build, 20 rule tests, audit). The restatement matches the task. No targeted command was needed. Conclusion: both findings are fixed and there are no new findings.
