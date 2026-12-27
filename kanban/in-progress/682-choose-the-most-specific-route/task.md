# Choose the most specific route

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-gen-model-01:** Constructed: a command in a group can lose to a more general command, because the group words do not count.
- [ ] **RR-gen-model-04:** Constructed: `-s` alone never reaches an app's default command.
- [ ] **RR-surface-04:** Constructed: an option's type on one route can reject a valid command on another route.

## What to do

- **Confirm first:** surface-04, with the pair `ship now --ratio {ratio:double}` and `zoom --ratio fast`. The older pair does not fail.
- Compute the score from the group words and the route words together, in one place.
- Convert option values only after the word and count checks.
- Stop reserving a lone `-s` or `--search`.

## Findings

### RR-gen-model-01

- **Where:** `ir-builders/ir-route-builder.cs:51-52`, `:17-18`; `ir-builders/ir-group-builder.cs:9-10`, `:32-36`;
`extractors/endpoint-extractor.cs:186`; used at `emitters/interceptor-emitter.method-body.cs:136`
- **Fix:** make the score a computed property of `RouteDefinition`, over the prefix words and the segments. `Literals` already joins the
  two. Then delete the `ComputedSpecificity` parameter and both sums. Correct the Design line in `ir-route-builder.cs`.

### RR-gen-model-04

- **Where:** `models/built-in-flags.cs:30-36`; `emitters/route-matcher-emitter.cs:145-151`
- **Fix:** take `--search` and `-s` out of `PatternMatchExpression`, and build that text from `HelpForms`, `VersionForms` and
  `CapabilitiesForms`. Delete `All`, `SearchForms`, `JsonArgsForm` and `IsBuiltInFlagRoutePattern`, which nothing reads.

### RR-surface-04

- **Where:** `emitters/route-matcher-emitter.cs:183-216`; `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs:266-282`
- **Fix:** convert after the word and count checks. The test needs the new pair. Enabling the skipped test proves nothing.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-surface-04. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T29 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
