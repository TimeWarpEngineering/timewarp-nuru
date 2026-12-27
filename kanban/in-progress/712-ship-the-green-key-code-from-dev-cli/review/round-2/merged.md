# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2992c73542bbcabf9b150cc1cb1c7527c16d559a..d024c063122e42dd8b61d0a9842050d47c32501d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-paths.cs:14

Opportunity. GreenKeyPaths silently dropped any ExcludedPrefixes entry that did not end in '/'. Resolved in 3d399559b: the constructor validates a read-only snapshot and throws an ArgumentException naming the bad entry, both EndsWith guards are deleted, the property is get-only so a with-expression cannot bypass the check, the Design region states the rule, and the test Excluded_prefixes_must_end_in_a_slash covers the empty and slashless cases.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-manifest.cs:2

Opportunity. Region text was stale after the move. Resolved in 3d399559b: the manifest Purpose is limited to the line layout and hash, its Design region names GreenKeyPaths as the owner of input selection, and the Nuru sentence is gone from the runner-image Design region. A search of the shipped green-key folder for 'nuru' finds nothing.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/712-ship-the-green-key-code-from-dev-cli/work.md:43

Opportunity. The How to validate record did not cover the tools/dev-cli compile. Resolved: the record now lists `dotnet run --file tools/dev-cli/dev.cs -- self-install` as passed after the M1 change. Targeted check: `strings -el bin/dev`, run to see whether the installed binary was built with the fix. It contains the new exception text.

## Reviewer summary

Task 712 round 2 review, effort 1, general axis. I reviewed the fix delta since round 1 (3d399559b) at d024c0631. All three earlier findings are fixed and I found nothing new, so the disposition is clean.

M1: GreenKeyPaths now throws an ArgumentException that names any empty prefix or prefix without a trailing slash. The silent skips are gone, and a test covers both cases. M2: the manifest and runner-image comments now describe the shared code and no longer state Nuru facts. M3: the validation record now includes the dev self-install result.

Nuru's own exclusion list passes the new check and still matches the workflow's paths-ignore list. The implementer restatement matches the task, so I recorded no misread. Master is ahead of this branch, but no commit there touches the DevCli source, dev-cli, green-key test or workflow files.

I ran no build, test, audit or hooks. For M3 I ran one targeted read-only check, `strings -el bin/dev`, to see whether the installed CLI was built with the fix. It contains the new exception text. I added the review disposition to Results in work.md and left it unstaged for the host.

Follow-up for T59, carried from round 1 and not a finding here: timewarp-architecture keeps kanban .gitkeep files as key inputs and uses per-gate markers. Prefix and exact-file exclusions cannot express the .gitkeep rule, so its adoption task must handle that.
