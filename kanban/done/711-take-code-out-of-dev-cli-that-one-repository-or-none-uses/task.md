# Take code out of DevCli that one repository, or none, uses

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 709

## Checklist

- [x] **RR-devcli-13:** Delete DevAuditTreeStamp.
- [x] **RR-devcli-14:** Every consumer compiles code that one repository, or none, uses.

## What to do

- Delete `DevAuditTreeStamp`, the wrapper and the two old config paths. Move the two nuru-only package checks to `tools/dev-cli/`.
- `ReadAssemblyBuildInfo` stays, because the new release check uses it. Move Roslynk's config file when it takes the new version.
- The runner's Design says that a throwing cache counts as no key, and the code does not catch it. Fix one of the two.

## Findings

### RR-devcli-13

- **Where:** `services/dev-audit-tree-stamp.cs`; `services/dev-audit-runner.cs:16`; `:59`; `:91-94`
- **Fix:** delete the 150-line class, its test and its documentation. Keep `IDevAuditPassCache`, which ganda implements. Guard the two
  calls, or correct the Design.

### RR-devcli-14

- **Where:** `services/nupkg-layout-check.cs:43`; `:89`; `services/packable-project-service.cs:252-257`;
`services/dev-cli-config-locator.cs:14-15`; `:58-64`
- **Fix:** move the nuru parts. Delete the wrapper and both old paths, and move Roslynk's file when it takes a new pin. Most of
  the 174-line locator exists to rank the old paths and to warn about them.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T57 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
