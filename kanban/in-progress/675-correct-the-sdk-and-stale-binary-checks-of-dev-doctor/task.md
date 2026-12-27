# Correct the SDK and stale-binary checks of `dev doctor`

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-devcli-02:** dev doctor fails a valid global.json.
- [ ] **RR-devcli-05:** The stale-binary check misses changes that arrive through the package pin.

## What to do

- A `global.json` without `sdk.version` passes. Only a file that does not parse fails.
- Compare the binary with `Directory.Packages.props`, `Directory.Build.props` and `global.json` too.

## Findings

### RR-devcli-02

- **Where:** `services/dev-doctor-dotnet-checks.cs:35-41`; `:67-94`
- **Fix:** no `sdk.version` means no request: pass, as when there is no file. Only a file that does not parse fails. Return the two
  cases as different values, not one null.

### RR-devcli-05

- **Where:** `services/dev-doctor-dev-binary-check.cs:51-62`
- **Fix:** use one rule. Ganda already has a better one: `timewarp-ganda-audit/dev-cli-freshness.cs` compares the commit stamped in the
  binary with the inputs of its build. Move that rule to DevCli and let ganda use it. The smallest fix is to add
  `Directory.Packages.props`, `Directory.Build.props` and `global.json` to the compared files.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T23 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
