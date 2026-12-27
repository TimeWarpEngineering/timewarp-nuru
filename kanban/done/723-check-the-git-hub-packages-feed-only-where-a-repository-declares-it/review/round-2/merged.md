# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bc151f3afdf53e341b4143889110d2764748413f..22c2632e482cc8d7e47b7bf116d2cf90b4d6fc4d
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/dev-doctor.md:54

Opportunity (documentation drift). dev-doctor.md described both nuget checks as unconditional and named timewarp-nuru as a repo that gets the cleared-feed warning. Trigger (produced): run `dev doctor` in a repo that does not declare GitHub Packages. Fixed in e6acf2212: the guide states the opt-in rule, the not applicable result, and that a user-level source alone does not opt a checkout in. Both table rows include the undeclared case, the `--fix` section is limited to repos that declare the feed, the timewarp-nuru example is removed, and readme.md:17 is qualified. The text matches ResolveIfDeclared, RunAsync and FixAsync.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:82

Violation, constructed. ResolveIfDeclared reads only ResolvedPackageFeeds and drops PackageFeedsResolution.Error. Trigger (constructed): checkVersionConfig.feeds holds an unknown or empty value such as "github-package"; no org repo checkout read in round 1 has one. Impact: both checks pass as not applicable, so doctor hides the typo, though `dev check-version` and `dev release` still refuse it. Fix: when Error is not null, return a warning or failure that carries the resolver's error text. Recurrence: a doctor test with an invalid feeds value. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 reviewed the fix for M1, which changes only dev-doctor.md and the DevCli readme (commit e6acf2212). M1 is fixed, there are no new findings, and nothing is open.

The guide now says both nuget checks apply only when checkVersionConfig.feeds includes github-packages or the checkout's own nuget.config lists the source. It also says they otherwise pass as not applicable, and that a user-level source alone does not opt a checkout in. I compared this with ResolveIfDeclared, RunAsync and FixAsync, and it matches the code. The wrong timewarp-nuru example is gone, and the readme's doctor row now has the same condition.

M2 stays wontfix: a mistyped feeds value reads as not applicable in doctor. No org repo checkout read in round 1 has such a value, and dev check-version and dev release still refuse it.

I ran no build, tests or audit. The recorded Results cover the documentation fix with a `dev doctor --only nuget` run and an audit with 0 failures and 3 warnings. The implementer restatement still matches the task, so there is no misread to record. I added the review disposition (accepted exceptions) under Results in work.md and left the file unstaged for the host.
