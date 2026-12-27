# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 2506cb89032d914731b26ff3846578c181305cd0..67448a69b1d2db5ad0b98262da13e6a4e359a04f
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:89

Violation, fixed in round 2 and unchanged by this delta. With --json-args, a mistyped option bound as a positional value and the command ran. The JSON positional loop now rejects an unconsumed option-like token before `--` with the normal path's check and message. Raw catch-all routes are exempt and tokens after `--` are left alone. Covered by the shared argument table and a JSON-destination case in routing-33-json-args.cs.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:64

Violation, fixed in round 2 and still fixed after this delta. A bare JSON-valued option reported a missing value although the JSON supplied it. The scan still emits no missing-value failure for ValueShape.Json slots, so the existing InvalidValue error is shown. Covered by the bare --Body case in operation-endpoint-derivation-initializers.cs.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:127

Violation, fixed in round 3. On a route with a literal after a parameter, the --json-args path lost the option error and printed `Unknown command`. The parameter case is guarded by `__litOk` alone, so later literals stay aligned and the first error is kept. This delta changes only the text of the bare optional option error, and the routing-33b test now expects `Missing value for option 'title'`.

## Reviewer notes

Reviewed the delta since round 3 (73c8b54c2..67448a69b): the missing-value message choice in json-args-emitter.attempt.cs, the changed routing-33b assertion, and the updated work.md record. Confirmed from the CI log that generator-59 was the one failing test and that this branch does not edit it. Traced slot.Required through slot creation and binding: required options keep the old message, optional ones get the new one, and JSON-valued options emit none. The error kind and the failed-attempt state are unchanged. The recorded gates cover the changed test, the failed CI test, the build and the audit. Also did a dry-run merge with origin/master, because task 690 changed the same emitter files: it is clean at HEAD, and the merged scanner uses the new local names consistently. It was not compiled. The goal restatement matches the task. No new findings.
