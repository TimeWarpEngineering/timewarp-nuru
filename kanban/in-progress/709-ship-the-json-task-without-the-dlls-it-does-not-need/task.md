# Ship the JSON task without the DLLs it does not need

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 668
- 708

## Checklist

- [ ] **RR-package-08:** The JSON task ships 12 MB it does not need, and runs slower because of it.

## What to do

- **Confirm first:** build one consumer app against a package without the six support files, and compare the generated JSON context.
  Stop here if it differs.
- Then try loading Roslyn from the SDK, and time several builds. The gain of 0.4 s was measured once. The size, 12.2 MB, was measured
  twice.

## Findings

### RR-package-08

- **Where:** `nuru.csproj:153-163`; `source/timewarp-nuru-devcli/content/any/services/nupkg-layout-check.cs`
- **Fix:** stop packing the first six. Load Roslyn from the SDK folder. The repo already caps its Roslyn version at the SDK's
  (`.editorconfig:446`), so the version is available. Test Visual Studio's MSBuild before relying on this, if anyone uses it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-package-08. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T55 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
