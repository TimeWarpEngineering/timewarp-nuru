# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2506cb89032d914731b26ff3846578c181305cd0..f754f85832eac4c5a894b40524c644248b2fa007
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:82

Violation. With --json-args, a mistyped option binds as a positional value and the command runs. The normal path rejects the same arguments. Trigger (an ordinary mistyped option), on the test route `ship {destination} --tag,-t {tag}* --verbose,-v`: `ship --tag a b --verbos --json-args '{"destination":"prod"}'` exits 0 and prints `[a,b]|False|--verbos`, so the typo replaces the JSON destination. Without --json-args, `ship --tag a b --verbos` exits 1 with `Unknown option '--verbos'. Did you mean '--verbose'?`. This change makes it worse. By reading the old scanner, `--tag` took only `a`, `b` became the destination, and `--verbos` failed as an unexpected argument. The greedy run now consumes `b`, which leaves the destination slot free for the typo. The one-value form `ship --tag a --verbos --json-args '{}'` also exits 0 with destination `--verbos`; that case predates this change and has the same cause. Impact: a command can run against the wrong target with no error, and the same arguments are still accepted or rejected depending on --json-args, which is what RR-emit-05 set out to remove. Cause: the positional loop adds every unconsumed token, and no json-args emitter calls NuruUnknownOption.IsOptionLike. The shared give-back code skips option-like tokens because it expects a later unknown-option check to reject them. Fix: in the JSON positional loop, when an unconsumed token before __endOfOptions_0 is option-like, set __ok = false and record an unknown-option bind error, reusing the normal path's check and message where possible. Keep the raw catch-all exemption and leave tokens after `--` alone. Recurrence: add a mistyped option after a repeated run to the shared argument table, plus the case where JSON supplies the destination. Targeted command: `dotnet build` of one probe runfile in a temp folder, then four runs of its output, to confirm the suspected misbinding.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/json-args-emitter.attempt.cs:60

Violation. A bare JSON-valued option now gives a misleading error on the --json-args path. Trigger: an operation endpoint with a non-nullable JSON member, called as `t508jsonreq --Body --json-args '{"Body":{"Name":"ada"}}'`. Before this change the scan only set __av_Body, and EmitFill reported InvalidValue, `--Body is JSON. Pass it with --json-args.` Now EmitOptionScan's else branch records MissingValue first, so the user sees `Missing required value 'Body'` although the JSON supplies Body. Impact: the exit code is still 1, but the message and the NuruBindErrorKind are wrong and differ from the normal path, where EmitJsonMemberGuard still says the option is JSON. Found by reading the emitter, not run. Fix: do not emit the missing-value failure for slots with ValueShape.Json, so the presence bit alone leads to the existing InvalidValue error. Recurrence: add a bare `--Body` case with --json-args to Should_reject_argv_for_a_required_json_member in tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-initializers.cs, and run that file, because the recorded results do not cover JSON-valued options.

## Reviewer summary

Round 1 review of task 691 at f754f8583. The main change is right. The `--json-args` path now emits the same option scanner as the normal path, the duplicate scanner is deleted, and one table of arguments runs through both paths. I confirmed that `ship --tag a b prod --json-args '{}'` binds tags a,b and destination prod.

Two findings are open:
- M1 (bug): the JSON path still has no unknown-option check. With the new greedy scan, a mistyped option after a run of values now runs the command with the typo as the destination. Before this change that call was an error.
- M2 (nit): a bare JSON-valued option such as `--Body` now reports "Missing required value" even when the JSON supplies it. It used to say the option is JSON.

I ran one targeted check, for M1. It was a small runfile in a temp folder outside the repo, built once with the analyzer wired in and run with four argument lists. The temp folder is deleted. I found M2 by reading the emitter and did not run it.

I did not run the full build, the test suite or the audit. The recorded results cover the build, three routing test files and the audit. They do not include the operation-endpoint tests that cover JSON-valued options, so run those in the fix pass.

The implementer's goal restatement matches the task, so there is no misread to record. I changed no product or kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2
