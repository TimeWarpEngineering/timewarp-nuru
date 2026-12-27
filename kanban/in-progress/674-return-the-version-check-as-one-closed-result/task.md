# Return the version check as one closed result

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 673

## Checklist

- [ ] **RR-devcli-10:** Constructed: check-version says "safe to release" for a version below the latest one.
- [ ] **RR-devcli-15:** Results travel through the process exit code, and two commands repeat the version check.

## What to do

- One service returns: new, partly published, all published, lookup failed, no packages, or behind. `check-version`, `release` and the
  release job each switch on it.
- "Behind the latest version" fails. Widen the Purpose region of `check-version` to say so.

## Findings

### RR-devcli-10

- **Where:** `endpoints/check-version-command.cs:216-241`; `services/prerelease-distance.cs:75`
- **Fix:** fail when the source version is lower than the latest one. The Purpose region claims only "has not already been released",
  so widen it in the same change.

### RR-devcli-15

- **Where:** `endpoints/check-version-command.cs:71`; `:102-210`; `endpoints/release-command.cs`;
`endpoints/release-command.guards.cs:91-179`
- **Fix:** one service that returns a closed outcome: new, partly published, all published, lookup failed, or no packages. Both commands
  and the release job switch on it. Give the guards of `dev release` the same shape: an ordered list of steps that each return a
  verdict, with one place that prints and sets the exit code.
- This does not propose a Ramani machine. Task 568 evaluated one for this pipeline and decided "not now", because the steps are a
  straight line and the lasting state is outside the process. The code still fits that reason.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T22 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
