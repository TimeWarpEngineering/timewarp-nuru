# Move to the new Terminal API

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-terminal#077
- TimeWarpEngineering/timewarp-terminal#079

This waits for the next release of `TimeWarp.Terminal` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-ansi-text-08:** Cut the named-color list to what is used; it is also inaccurate.
- [ ] **RR-core-io-09:** ITerminal supplies the IConsole write bridges.

## What to do

timewarp-nuru: move to the new API. Replace the three CSS color uses in samples, and delete the write bridges in two files.

## Findings

### RR-ansi-text-08

- **Where:** `ansi-colors.cs:50-189`; `ansi-color-extensions.cs:87-141,171-218`
- **Fix:** delete the CSS block and its 15 methods; replace the three uses in Nuru samples. Callers
  who want a palette color can pass a code to `WithStyle`. If the names should stay, generate them
  from the CSS list. The unused background methods are ordinary features, so removing them is the
  owner's decision.

### RR-core-io-09


## Constraints

- Check that each place still looks as described before changing it. The review read snapshot eb0ee81da.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T30 of the repository review in TimeWarpEngineering/timewarp-terminal#065. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
