# Correct examples that do not compile, and check more documents

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 681

## Checklist

- [x] **RR-surface-06:** Documentation drift: five examples cannot compile, and the check that should find them does not look there.
- [x] **RR-surface-09:** Documentation drift: three wrong statements in the tw-nuru skill.

## What to do

- Correct the five examples. The fifth is the local function of task 681. Correct the three statements in the `tw-nuru` skill.
- Add `skills/`, the sample readmes and the developer guides to the snippet check.

## Findings

### RR-surface-06

- **Where:** `documentation/user/features/telemetry.md:211`; `documentation/user/guides/best-practices.md:335`; `samples/endpoints/readme.md:15`;
`samples/endpoints/15-httpclient/readme.md:73`; `documentation/developer/guides/aot-compilation.md:155`;
`skills/tw-nuru-verify/scripts/nuru-consumer-check.sh:675-695`
- **Fix:** correct the five. Add `skills/`, `samples/**/*.md` and `documentation/developer/guides/` to the check. Build a block with `[NuruRoute(`
  next to a two-line main program.

### RR-surface-09

- **Where:** `skills/tw-nuru/SKILL.md:542`; `:506`; `:446`
- **Fix:** delete the first sentence. Write `#:package TimeWarp.Nuru@4.0.0-beta.30`, and name the HTTP package. Most of the skill's other examples
  were built and are correct.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T68 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
