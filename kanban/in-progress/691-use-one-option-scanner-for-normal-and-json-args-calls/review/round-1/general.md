# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2506cb89032d914731b26ff3846578c181305cd0..f754f85832eac4c5a894b40524c644248b2fa007
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:82

Violation. With --json-args, a mistyped option binds as a positional value and the command runs. The normal path rejects the same arguments. Trigger (an ordinary mistyped option), on the test route `ship {destination} --tag,-t {tag}* --verbose,-v`: `ship --tag a b --verbos --json-args '{"destination":"prod"}'` exits 0 and prints `[a,b]|False|--verbos`, so the typo replaces the JSON destination. Without --json-args, `ship --tag a b --verbos` exits 1 with `Unknown option '--verbos'. Did you mean '--verbose'?`. This change makes it worse. By reading the old scanner, `--tag` took only `a`, `b` became the destination, and `--verbos` failed as an unexpected argument. The greedy run now consumes `b`, which leaves the destination slot free for the typo. The one-value form `ship --tag a --verbos --json-args '{}'` also exits 0 with destination `--verbos`; that case predates this change and has the same cause. Impact: a command can run against the wrong target with no error, and the same arguments are still accepted or rejected depending on --json-args, which is what RR-emit-05 set out to remove. Cause: the positional loop adds every unconsumed token, and no json-args emitter calls NuruUnknownOption.IsOptionLike. The shared give-back code skips option-like tokens because it expects a later unknown-option check to reject them. Fix: in the JSON positional loop, when an unconsumed token before __endOfOptions_0 is option-like, set __ok = false and record an unknown-option bind error, reusing the normal path's check and message where possible. Keep the raw catch-all exemption and leave tokens after `--` alone. Recurrence: add a mistyped option after a repeated run to the shared argument table, plus the case where JSON supplies the destination. Targeted command: `dotnet build` of one probe runfile in a temp folder, then four runs of its output, to confirm the suspected misbinding.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:60

Violation. A bare JSON-valued option now gives a misleading error on the --json-args path. Trigger: an operation endpoint with a non-nullable JSON member, called as `t508jsonreq --Body --json-args '{"Body":{"Name":"ada"}}'`. Before this change the scan only set __av_Body, and EmitFill reported InvalidValue, `--Body is JSON. Pass it with --json-args.` Now EmitOptionScan's else branch records MissingValue first, so the user sees `Missing required value 'Body'` although the JSON supplies Body. Impact: the exit code is still 1, but the message and the NuruBindErrorKind are wrong and differ from the normal path, where EmitJsonMemberGuard still says the option is JSON. Found by reading the emitter, not run. Fix: do not emit the missing-value failure for slots with ValueShape.Json, so the presence bit alone leads to the existing InvalidValue error. Recurrence: add a bare `--Body` case with --json-args to Should_reject_argv_for_a_required_json_member in tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-initializers.cs, and run that file, because the recorded results do not cover JSON-valued options.

## Reviewer notes

Reviewed the full product diff from 2506cb890 to f754f8583, the JSON slot, validation, assign and bind emitters it feeds, the normal matcher and alias matcher, the original RR-emit-05 evidence, the new test, and the recorded results.

What holds: the normal matcher's emitted behaviour is unchanged by reading. The flag, single-value and repeated-value loops were folded into EmitOptionScan with the same order of checks, and the missing-value guard moved into an else branch with the same effect. Scanner locals use index zero inside a separate scope for each JSON attempt, so they do not collide. Slot list and flag shapes agree with the option definition's IsRepeated and IsFlag, so the JSON path passes the right kind of variable to the scanner. The JSON required-positional count matches the normal count for group words, literals, `--` and alias words, and correctly drops positionals that JSON supplies. The old scanner and its FlagCondition helper are fully removed. The shared argument table does what the task asked.

What does not hold: the scanner is shared, but the unknown-option check that the normal path relies on afterwards is not. A mistyped option can therefore bind as a positional (M1, confirmed by running it). JSON-valued options pick up a missing-value error that hides the correct message (M2, by reading).

The recorded gates cover the build, three routing test files and the audit. The restated goal matches the task. Conclusion: a fix pass is needed for M1 and M2.
