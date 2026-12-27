# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 72619d2d1b62417c5008cbeccb2064a5ef80706e..e07fc4e8244a66a7ba4cca7ff6d47e7c6f78e61a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/user/reference/builder-api.md:254

Opportunity (documentation drift). The user reference and glossary still documented APIs this change deletes: the Path and AppContext entry-point members, `.Map(configureRoute)`, and ITypeConverterRegistry. Fixed in 0288df127: the `.Map(configureRoute)` row and the Path text are deleted, the AppContext members are attributed to TimeWarp.Amuru, and the glossary entry is now Custom Type Converters with an example that matches IRouteTypeConverter (ConstraintAlias, TargetType, two-argument TryConvert). The one link to the old glossary anchor was updated. Dated history was left alone, as asked.

### M2 — Severity: suggestion — Status: fixed

- Location: changelog.md:117

Opportunity. The breaking removal of public API was missing from the changelog, and a rename bullet still gave advice for the deleted ITypeConverterRegistry. Fixed in 0288df127: Unreleased has a BREAKING bullet under Removed, tagged (685), that names every removed public type and overload with its replacement, and the ITypeConverterRegistry clause is gone from the rename bullet. Checked against the public declarations removed from source; none are missing.

## Reviewer notes

Reviewed the fix delta 72619d2d1..e07fc4e82, which changes only changelog.md, glossary.md, builder-api.md and the task kitchen.

M1: read the new builder reference and glossary text against the code. The glossary example matches IRouteTypeConverter, and its literal alias is a form the generator reads at compile time. TimeWarp.Amuru's source declares both AppContext members and returns null when the runtime data is absent, as the reference now says. No Markdown file outside kanban still uses the old glossary anchor or heading.

M2: compared the new changelog bullet with every public declaration removed from source/ since the task base. All removed public types and overloads are named. DefaultTypeConverters, the HelpOptions pattern lists and the telemetry Effective* members were internal, so they need no entry. The replacements named in the bullet exist: AddRepl, AddTypeConverter, Map(string), and TestTerminalContext in TimeWarp.Terminal.

Record: Results and How to validate cover the fix pass with a build, five routing files and an audit. There is no full test run in the record; CI supplies it. A trial merge with the local origin/master ref had no conflicts, and its added lines do not use the main removed names. No gate or targeted command was run.

Conclusion: M1 and M2 are fixed, with no new findings.
