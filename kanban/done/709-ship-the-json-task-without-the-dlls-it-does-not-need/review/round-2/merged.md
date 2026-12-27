# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 39f58e702599fc6a4d390bf4e97593c26b510fe7..9d8dbf9eb52e72b6d6b477218d697c9fa7eabea1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: nit — Status: fixed

- Axis: general
- Location: Directory.Packages.props:109

Opportunity. The comment on the Microsoft.Build.Utilities.Core pin still said the build-task payload copies Microsoft.Build.Framework.dll and that the nupkg layout gate checks it, which this change made false. Fixed in c31e3200a: the comment now says the consumer's SDK supplies the MSBuild assemblies at runtime, so the Nuru package omits them. This matches the pack list in timewarp-nuru.csproj and NupkgLayoutCheck.

## Reviewer summary

Round 2 is clean: M1 is fixed and I found nothing new.

I reviewed the changes since round 1 (39f58e702..9d8dbf9eb). The only product change is the comment on the Microsoft.Build.Utilities.Core pin in Directory.Packages.props. It now says the consumer's SDK supplies the MSBuild assemblies at runtime and the Nuru package omits them. That matches the three-DLL pack list in timewarp-nuru.csproj and the layout check. No versions or build settings changed. A search outside kanban, build output and .git found no other mention of the dropped MSBuild DLLs.

I ran no build, tests or audit. work.md records the layout parity test passing 3/3 and the audit passing with 0 failures after the fix.

I added the review disposition (clean, 2 rounds) to the Results in work.md and left it unstaged for the host.

Remaining risk: Visual Studio's MSBuild is still untested, as work.md says. No workflow in the repo was found that uses it.
