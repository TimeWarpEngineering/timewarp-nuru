# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 72619d2d1b62417c5008cbeccb2064a5ef80706e..e07fc4e8244a66a7ba4cca7ff6d47e7c6f78e61a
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
- Location: documentation/user/reference/builder-api.md:254

Opportunity (documentation drift). The user reference and glossary still documented APIs this change deletes: the Path and AppContext entry-point members, `.Map(configureRoute)`, and ITypeConverterRegistry. Fixed in 0288df127: the `.Map(configureRoute)` row and the Path text are deleted, the AppContext members are attributed to TimeWarp.Amuru, and the glossary entry is now Custom Type Converters with an example that matches IRouteTypeConverter (ConstraintAlias, TargetType, two-argument TryConvert). The one link to the old glossary anchor was updated. Dated history was left alone, as asked.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:117

Opportunity. The breaking removal of public API was missing from the changelog, and a rename bullet still gave advice for the deleted ITypeConverterRegistry. Fixed in 0288df127: Unreleased has a BREAKING bullet under Removed, tagged (685), that names every removed public type and overload with its replacement, and the ITypeConverterRegistry clause is gone from the rename bullet. Checked against the public declarations removed from source; none are missing.

## Reviewer summary

Round 2 reviewed the fix pass for task 685 (72619d2d1..e07fc4e82). Both round 1 findings are fixed, there are no new findings, and the disposition is clean.

M1: the builder reference no longer lists `.Map(configureRoute)` or the removed Path members, and it says the two AppContext members come from TimeWarp.Amuru. The glossary now describes custom converters through `IRouteTypeConverter` and `AddTypeConverter`, and its example matches the current interface. A search for the removed names finds no current documentation that teaches them. The remaining mentions are dated history or analysis, the 2025 completion design, the 3.0 migration guide, and the new changelog bullet.

M2: the changelog's Unreleased section has one BREAKING bullet under Removed that names every removed public type and overload, with replacements. The rename advice for `ITypeConverterRegistry` is gone. I compared the bullet with the public declarations removed from source, and none are missing. The other removed members were internal.

The implementer's restatement matches the task, so there is no misread to record. I added the review disposition to Results in work.md and left it unstaged.

I ran no build, test or audit. The implementer's record for the fix pass shows a clean build, five passing conversion test files and a clean audit. It has no full test run, so CI has to supply that. The branch is 28 commits behind the local origin/master ref. A trial merge with that ref had no conflicts, and its new commits add no use of the main removed APIs. I found no open pull request for the branch yet.
