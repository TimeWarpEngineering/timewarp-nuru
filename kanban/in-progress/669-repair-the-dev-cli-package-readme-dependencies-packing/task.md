# Repair the DevCli package: readme, dependencies, packing

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-package-03:** The DevCli package shows the readme of a different package.
- [ ] **RR-package-04:** DevCli is packed on every build, against the repo's own rule.
- [ ] **RR-package-12:** DevCli ships source that needs packages it does not declare; evidence gap: no source says why each app gets Nuru's dependencies.

## What to do

- **Confirm first:** package-12. Put DevCli 4.0.0-beta.31 beside Roslynk's pins and check that the build fails in shipped source.
- Pack DevCli's own readme, with absolute links to files that are not in the package.
- Delete `SuppressDependenciesWhenPacking`, and reference Nuru, Terminal, Mediator, Amuru and Amuru.Tools.
- Delete `GeneratePackageOnBuild`.
- **Done when** `devcli-consumer-check` builds against the packed package. The Nuru half of package-12 is task 726.

## Findings

### RR-package-03

- **Where:** `source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:36`
- **Fix:** pack `readme.md` from the project folder, as the daemon, MCP host and search projects do. Make its links to
  `dev-audit.md` and the other files absolute, because those files are not packed.

### RR-package-04

- **Where:** `source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:14`; `source/Directory.Build.props:31-38`
- **Fix:** delete the line. The shared props already cover Release.

### RR-package-12

- **Where:** `source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:15`; `nuru.csproj:31-67`
- **Fix:** for DevCli, declare the packages with their minimum versions, so restore reports a mismatch. For Nuru, write the reason into
  a comment on each group, or move the group out.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-package-12. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T17 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
