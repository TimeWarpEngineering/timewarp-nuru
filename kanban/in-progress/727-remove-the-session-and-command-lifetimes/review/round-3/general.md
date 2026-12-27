# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 57f4efd8aba7be04ec0a3ef9d494c11884541f29..dc1d7ab8ff9c6780e0a42b4a613418373f9932d5
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: changelog.md:119

Opportunity (documentation drift). The Unreleased 'Source-generated DI' entry described the removed session and command lifetimes and a NURU056 case that no longer exists. Fixed in afb165aea and still fixed at dc1d7ab8f: the entry describes singletons built once under a lock and a scope per REPL command or isolated call for AddScoped services, which agrees with the removal entry, now at line 136.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/global-usings.cs:7

Opportunity (deletion). 'global using Microsoft.Extensions.DependencyInjection.Extensions;' had no user left after the removal. Fixed in afb165aea and still fixed at dc1d7ab8f: the line is deleted, no source in timewarp-nuru needs it, and the build recorded on resume passed.

## Reviewer notes

Reviewed the delta 5919b8bb7..dc1d7ab8f. Outside the kanban folder it is one moved line in changelog.md; the rest is the resume note in task.md, the round 2 review files and work.md.

The moved entry's text is unchanged and it stays in the Unreleased 'Removed' section. The stated reason for the move holds: a trial merge with origin/master at 88a456771 reports no conflicts, and the merged section lists the 711, 708 and 727 entries once each.

A search of the merged tree outside kanban finds the removed method names only in that changelog entry, and no reference to the deleted construction provider. The commits master gained since the merge base touch DevCli, packaging and the JSON build task in source, not the dependency injection code this task changes.

The recorded results cover the delta: build, 24 tests in the five affected files, and audit were all rerun on resume. The implementer's restatement still matches the task, so no misread was recorded. The resume note's package and evidence instructions do not apply to this delta. Conclusion: M1 and M2 remain fixed and there are no new findings.
