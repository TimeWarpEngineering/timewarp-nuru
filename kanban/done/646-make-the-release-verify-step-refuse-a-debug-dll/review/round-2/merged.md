# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: de21df3bc0c7061af641e1f2fa57f757cf65a614..e5a21ed7beed3ec4d6ecd2f76d4f747430194576
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:239

Opportunity, documentation drift. Step 5/6 of the release guide did not mention the new DLL check or how to recover from its refusal. Fixed in 69962eb94: the guide now says every DLL in every package is opened, quotes the abort text exactly as workflow-command.release.cs prints it, explains that rerunning CI on the tagged commit reproduces the failure, and gives the remedy (upgrade the named dependency or fix the project's Release configuration, then bump the version and release from the corrected commit).

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity, documentation drift. The DevCli migration notes and the changelog did not mention FindDebugAssemblies or the nullable ReadAssemblyBuildInfo result. Fixed in 69962eb94: a section headed "Next release after 4.0.0-beta.31" says Release packages must come first, that updating DevCli alone leaves the check inactive in a custom pipeline, where to call it and when to stop, and that a native DLL returns null. The Unreleased section of changelog.md has an entry for 646 that links to the notes.

## Reviewer summary

Round 2 review of commit e5a21ed7b: M1 and M2 are both fixed, there are no new findings, and the disposition is clean.

The changes since round 1 are documentation and kanban files only; no code or tests changed. I compared the new text with the release endpoint and the shared helper. The release guide's Step 5/6 now describes the DLL check, quotes the exact abort text and gives a recovery that works once the tag is public. The DevCli migration notes tell repositories with their own pipeline to ship Release packages first, call the check after the package-set match, and stop before pushing. They also cover the new null result for native DLLs. The changelog has an entry that links to those notes.

I ran no build, tests or audit. I relied on the implementer's recorded results, which still apply because no code changed.

Risks to know about:
- The next Nuru release will be refused until Nuru takes Release builds of Amuru and Builder. Directory.Packages.props still pins Amuru 3.0.0-beta.18 and Builder 2.1.0-beta.3, here and on master. The refusal comes after the tag and GitHub Release are public, so it would use up a version number. I found no open Nuru task whose title covers that upgrade, so one is worth filing before the next release.
- Other repositories with their own release pipeline are not protected until they call the check themselves. Task 647 covers moving the pipeline into DevCli.

I recorded the disposition in work.md and left it unstaged.
