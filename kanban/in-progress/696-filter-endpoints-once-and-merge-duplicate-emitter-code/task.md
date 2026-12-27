# Filter endpoints once, and merge duplicate emitter code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 695

## Checklist

- [ ] **RR-emit-10:** Endpoint filtering and prefix removal is written twice.
- [ ] **RR-emit-11:** Dead and duplicate emitter code.

## What to do

- **Confirm first:** emit-11, as corrected.
- Filter each app's endpoints when the model is built. Treat an alias as a route with other words. Share one table writer between the
  two help emitters, and one `global::` helper.
- Keep the subscriptions to `TimeWarp.Nuru` in the telemetry emitter. The workflow spans use that name.

## Findings

### RR-emit-10

- **Where:** `nuru-generator.model.cs:126-221`; `emitters/interceptor-emitter.method-body.cs:269-364`
- **Fix:** compute each app's endpoints once when the model is built, store them on the app model, and
  delete the emitter copy. Keep the prefix per group type instead of one joined string. This also removes
  the wrong input behind RR-emit-01.

### RR-emit-11

- **Where:** listed per item
- **Fix:** delete the dead items, treat an alias as a route with a different literal prefix, and keep one
  type-name helper.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-emit-11. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T42 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
