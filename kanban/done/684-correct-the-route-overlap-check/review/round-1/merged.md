# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1f3b56185fda56b3b9a5ba5099fe398e069711ff..36ee89cbf4da63c794c779cfaaaf98d5ae56e30b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/overlap-validator.cs:301

Violation. The coverage check no longer reports routes that can never run when the higher route's parameter or option is typed. `Covers` returns false when `AcceptsType` sees a typed constraint against an untyped or differently typed one (lines 281, 302 and 320). The matcher claims the input before it converts: a failed conversion writes the invalid-value error and returns 1 (route-matcher-emitter.type-conversions.cs, `EmitTypeConversions`), and the NURU_R001 descriptor says conversion failures are 'not fallback to other routes'. So a typed higher route still shadows the lower one. Trigger: `get {id:int} --verbose` with a bound bool, then `get {name}`. The structures differ, so NURU_R001 does not fire either. Checked with one targeted command, `dotnet run app.cs` on a throwaway app outside the repo, to confirm this suspicion: it built with no diagnostic, `get 5` ran the first route, and `get foo` printed "Invalid value 'foo' for parameter 'id'. Expected: int" with exit 1. The second route never ran. The code before this change reported NURU_R003 for this pair. Impact: the change removes a correct build error, and the card's fix text asks only for options and positional count, not types. No org repo is known to hold such a pair, since the old error would have stopped its build. This is still a bug because the change weakens an existing check and the record does not say so. Fix: drop the type comparison for positional parameters and for non-repeated options. Keep it for repeated options, because a typed repeated element stops at the first token that does not convert and can skip the route when a required positional or catch-all follows (`RepeatedElementAccepts` in route-matcher-emitter.option-parsing.cs). Pairs with the same structure signature would then report NURU_R003 beside NURU_R001 again, so either skip pairs NURU_R001 already reports or update the `.Single()` assertions in generator-30. Recurrence: add a generator-30 test that `get {id:int} --verbose` plus `get {name}` reports NURU_R003, and state the claim-before-convert rule in the Design region.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/overlap-validator.cs:287

Opportunity. `HasRawCatchAll != HasRawCatchAll` returns false in both directions. It is right when only the lower route is raw, because a non-raw route rejects unknown options. It is too broad when the higher route is raw, because `{**args}` takes every remaining token. Trigger: `{**args}` beside `Map("")`, or `tail {**args}` beside `tail`. The raw route scores 10 points higher and runs first. The targeted app from M1 also held the `tail` pair: it built with no diagnostic, and `tail` ran the raw route. The old code reported NURU_R003, and documentation/user/features/routing.md:129-131 describes that error for the equivalent `{*args}` pair. One edge exists for a raw route with leading literals: in an app with AddConfiguration, a configuration override placed before the command makes the raw route miss (routing-43, `Should_miss_a_raw_route_when_the_override_precedes_the_literal`), so by reading, the plain route could still run there. A raw route with no leading literal has no such gap. Fix: return false only when the lower route is raw and the higher one is not. If the override edge should keep literal-prefixed pairs silent, limit the report to raw routes with no leading literal and record that choice in the Design region. Recurrence: a generator-30 test for `{**args}` plus `Map("")`, and one for `tail {file}` plus `tail {**args}` staying silent.

## Reviewer summary

Round 1 review of task 684 at 36ee89cbf. All three card items are implemented: NURU_R003 now needs a coverage check, NURU_R001 compares options by position, and aliases join all three checks in the declaring route's dispatch order. Each item has a test, and the goal restatement matches the card.

Two findings are open. M1 (bug): the new coverage check treats a differently typed parameter as "not accepted", but the matcher returns exit 1 on a failed conversion and never tries the next route. Routes that can never run now build without NURU_R003, where the old code reported them. M2 (suggestion): the same silence applies to a raw catch-all that ranks above another route.

I ran one targeted check, a throwaway app outside the repo, because I suspected those two cases. It took two tries, since the first build lacked the interceptors setting. The app built with no NURU_R003 and showed both shadowed routes never running. I deleted it afterwards.

I did not run the build, tests or audit. The recorded results cover the build, the focused test file (8 passed) and the audit, but not the full CI test run, so CI has to confirm that the alias checks raise no new errors elsewhere. I added a short round note to work.md. Disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2
