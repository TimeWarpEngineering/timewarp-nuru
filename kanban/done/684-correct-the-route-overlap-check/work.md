## Session

- Implemented in task/684-correct-the-route-overlap-check on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:10:04Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 43499c3f-0a39-4c04-8ee3-0e17560ffe8b, max-turns 120, artifacts verdict.json — 2026-12-27T08:13:12Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:17:40Z

## Goal (implementer restatement)

Correct the route overlap check
- **RR-parsing-07:** Constructed: NURU_R003 calls a route unreachable when it can run.
- **RR-parsing-08:** Constructed: NURU_R001 compares the wrong options.
- **RR-parsing-09:** Constructed: route aliases are left out of the overlap check.
- Call a route unreachable only when the first route also accepts everything the second one does.
- Compare options by position. Include aliases. task 695 gives aliases their final form, and this task does not wait for it.
- **Fix:** report a route only when the first one also has each of its options and takes at least as many positionals. Partial overlap needs its own message, or none, because the score already decides it.
- **Fix:** both routes have the same structure signature at this point, so compare options by position, as the parameters above are.
- **Fix:** add one entry per alias to the groups, with the alias words in place of the group prefix and literals.

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Round 1 fix pass addresses M1 (conversion timing) and M2 (raw catch-all coverage).

Confirmed the validator grouped only canonical routes, matched absent short forms to one another, and reported every lower-scoring route sharing a required signature. The matcher emits aliases in their declaring route's dispatch order. The validator keeps that order and uses the declaration for source locations.

The grouped fluent fixture produced NURU_I001 because the generator could not trace the builder. The passing alias fixture exercises multiword replacements without a separate group prefix.

## Results

The overlap validator checks that an earlier route accepts the later route's options and positional inputs before reporting NURU_R003. It compares option constraints by position for NURU_R001 and checks aliases against canonical routes and other aliases for all three diagnostics. Scalar conversion failures end dispatch, so typed routes can shadow later routes. Repeated options retain their element checks. A bare raw catch-all shadows the empty route, while a leading configuration override can bypass a literal-prefixed raw route.

### How to validate

- Smoke — run the build, focused generator file and repository audit below.
- Expect — partial overlaps compile without NURU_R003, full shadows still report it, only differing option constraints trigger NURU_R001, and duplicate aliases report NURU_R002 at the declaration.
- Expect — typed scalar shadows and the bare raw catch-all produce NURU_R003. Pairs already reported by NURU_R001 get no second diagnostic.
- `./bin/dev build` passed after moving a comment into Design (TWA0053).
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs` passed both files in order.
  - `generator-30-nuru-r003-overlap.cs` passed 10 of 10.
  - `routing-43-raw-catchall.cs` passed 19 of 19.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report mentions the active task 683, a task store read failure and 104 unmatched paths.

### Review

- Round 1 (effort 2, roster: general), 2026-12-27, reviewed `36ee89cbf`: 1 bug open (M1), 1 suggestion open (M2). Disposition pending a fix pass. The findings are under `review/round-1/`.
- Round 2 (effort 1, roster: general), 2026-12-27, reviewed `c787927e0` (fix commit `53ebd8b24`): M1 and M2 fixed, 1 new nit recorded as wontfix (M3, no test covers a literal-prefixed raw route beside the plain route). 0 open.
- Disposition: `accepted-exceptions`, see `review/disposition.md`. Final counts: 1 bug fixed, 1 suggestion fixed, 1 nit wontfix.
