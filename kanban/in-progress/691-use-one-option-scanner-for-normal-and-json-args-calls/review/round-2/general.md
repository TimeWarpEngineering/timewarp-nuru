# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f754f85832eac4c5a894b40524c644248b2fa007..3267d3f37ab32715de561211bcd38672c04ba68c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:85

Violation, now fixed. With --json-args, a mistyped option bound as a positional value and the command ran. The JSON positional loop now rejects an unconsumed option-like token before `--` using NuruUnknownOption.IsOptionLike and FormatMessage, the same check and message as the normal path. Raw catch-all routes are exempt and tokens after `--` are left alone. Confirmed by probe: `ship --tag a b --verbos --json-args '{"destination":"prod"}'` and `ship --tag a --verbos --json-args '{}'` both exit 1 with `Unknown option '--verbos'. Did you mean '--verbose'?`. `-prod` after `--` and `-5` still bind as the destination. The shared argument table and a JSON-destination case in routing-33-json-args.cs cover it.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:60

Violation, now fixed. A bare JSON-valued option reported a missing value although the JSON supplied it. The scan now emits no missing-value failure for ValueShape.Json slots, so the presence bit leads to the existing InvalidValue error, `--Body is JSON. Pass it with --json-args.` A bare `--Body` case was added to operation-endpoint-derivation-initializers.cs, and the recorded result for that file is 8/8. Checked by reading, not run in this review.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:123

Violation. On a route with a literal after a parameter, the --json-args path loses the option error and prints `Unknown command. Use --help for usage.` Trigger (an ordinary mistyped option), on a probe route `promote {env} now --verbose,-v`, the shape already used in routing-33b-json-args-stdin-and-defaults.cs:54: `promote prod now --verbos --json-args '{}'` exits 1 with `Unknown command`. Without --json-args the same arguments print `Unknown option '--verbos'. Did you mean '--verbose'?`. A bare value option hits the same cause: on `promote {env} now --title? {title}`, `promote prod now --title --json-args '{}'` also prints `Unknown command`, while `ship {env} --title? {title}` correctly names the missing value. This task introduced it. By reading the old emitter, nothing set __ok = false before the positional walk, so the typo case reported `Unexpected argument for 'promote {env} now ...'`. Impact: the exit code is still 1 and nothing runs, but the user is told the command does not exist. It also breaks the file's Design rule that a failure is reported when the route's literals match. Cause: the option scan and the new unknown-option check set __ok = false before the walk, and the parameter case is guarded by `if (__litOk && __ok)`. The parameter is then skipped, its token is compared with the next literal, __litOk becomes false, and the recorded failure is dropped. Fix: guard the parameter case with `__litOk` only, so positionals are still consumed after an earlier failure; `__fail ??=` already keeps the first error. This fix was not tried. Check that Should_name_a_missing_required_positional_when_later_literals_match still passes. Recurrence: add the mistyped-option and bare-value-option cases on a `{env} now` route to the --json-args tests. No route of this shape turned up outside this repo's tests in a text search of the org's master worktrees. Targeted command: `dotnet run probe.cs`, a small probe app in a temp folder outside the repo, to confirm the suspected wrong message.

## Reviewer notes

Reviewed the fix commit 28e3a0185 against M1 and M2, together with the code it reaches: the JSON attempt body, failure recording and route selection, the shared option scan, the normal path's unknown-option check, and the JSON fill step. Both earlier findings are resolved, and the new check matches the normal path's condition and message. The empty missing-value handler is safe in both the single-value and repeated branches. The new tests assert the right messages and no existing assertion was loosened. The recorded results cover both changed test files, the build and the audit. One new defect, M3: failures are now set before the positional walk, and that walk stops consuming parameters after a failure, so a route with a literal after a parameter reports an unknown command instead of the option error. It affects only the message and is a nit. The goal restatement matches the task.
