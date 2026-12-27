# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2992c73542bbcabf9b150cc1cb1c7527c16d559a..d024c063122e42dd8b61d0a9842050d47c32501d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-paths.cs:14

Opportunity. GreenKeyPaths silently dropped any ExcludedPrefixes entry that did not end in '/'. Resolved in 3d399559b: the constructor validates a read-only snapshot and throws an ArgumentException naming the bad entry, both EndsWith guards are deleted, the property is get-only so a with-expression cannot bypass the check, the Design region states the rule, and the test Excluded_prefixes_must_end_in_a_slash covers the empty and slashless cases.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-manifest.cs:2

Opportunity. Region text was stale after the move. Resolved in 3d399559b: the manifest Purpose is limited to the line layout and hash, its Design region names GreenKeyPaths as the owner of input selection, and the Nuru sentence is gone from the runner-image Design region. A search of the shipped green-key folder for 'nuru' finds nothing.

### M3 — Severity: nit — Status: fixed

- Location: kanban/in-progress/712-ship-the-green-key-code-from-dev-cli/work.md:43

Opportunity. The How to validate record did not cover the tools/dev-cli compile. Resolved: the record now lists `dotnet run --file tools/dev-cli/dev.cs -- self-install` as passed after the M1 change. Targeted check: `strings -el bin/dev`, run to see whether the installed binary was built with the fix. It contains the new exception text.

## Reviewer notes

Reviewed the fix delta 3d399559b: the prefix validation in green-key-paths.cs, the region edits in green-key-manifest.cs and green-key-runner-image.cs, the new rules test, and the updated work.md record. Also checked the code it reaches: Nuru's exclusion list, the consumer-check sample, the readme example and the workflow paths-ignore list. Every existing caller passes slash-terminated prefixes, so none hits the new exception. The removed test line pinned the old silent skip; its replacement asserts the exception that round 1 asked for, so no check was weakened. The record's 23 tests match the 23 test methods in the file. M1, M2 and M3 are fixed and there are no new findings.
