# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 3267d3f37ab32715de561211bcd38672c04ba68c..73c8b54c2cfe60f331ea1621a20768f6eb9ca52d
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:86

Violation, fixed in round 2 and unchanged by this delta. With --json-args, a mistyped option bound as a positional value and the command ran. The JSON positional loop now rejects an unconsumed option-like token before `--` with the normal path's check and message. Raw catch-all routes are exempt and tokens after `--` are left alone. Covered by the shared argument table and a JSON-destination case in routing-33-json-args.cs.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:61

Violation, fixed in round 2 and unchanged by this delta. A bare JSON-valued option reported a missing value although the JSON supplied it. The scan emits no missing-value failure for ValueShape.Json slots, so the existing InvalidValue error is shown. Covered by the bare --Body case in operation-endpoint-derivation-initializers.cs.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:124

Violation, now fixed. On a route with a literal after a parameter, the --json-args path lost the option error and printed `Unknown command`. The parameter case is now guarded by `__litOk` alone, so the parameter is consumed after an option error and the next literal still matches. `__fail ??=` keeps the first error, and `__ok` stays false, so a failed attempt still cannot be selected. Should_keep_option_errors_when_a_literal_follows_a_parameter covers a mistyped option and a bare value option on `promote {env} now`. The existing missing-positional test is unchanged, and the recorded result for that file is 5/5. Checked by reading, not run in this review.

## Reviewer notes

Reviewed the delta since round 2 (cfbcf27e4..73c8b54c2): the one-condition emitter change, its Design note, the new test in routing-33b-json-args-stdin-and-defaults.cs, and the updated work.md record. Traced how __ok, __litOk and __fail are reset per attempt, set in the positional walk, and used to select a route or report a failure. The change only lets positionals be consumed after an earlier failure. The first error is kept, a wrong literal still clears __litOk so its failure is dropped, and later validation still requires __ok. The Design region matches the code. The recorded gates cover the changed test file, both files from earlier rounds, the build and the audit. The goal restatement matches the task. No new findings.
