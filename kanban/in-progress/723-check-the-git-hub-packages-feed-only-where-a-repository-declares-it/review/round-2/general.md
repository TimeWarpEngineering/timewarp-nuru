# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bc151f3afdf53e341b4143889110d2764748413f..22c2632e482cc8d7e47b7bf116d2cf90b4d6fc4d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/dev-doctor.md:54

Opportunity (documentation drift). dev-doctor.md described both nuget checks as unconditional and named timewarp-nuru as a repo that gets the cleared-feed warning. Trigger (produced): run `dev doctor` in a repo that does not declare GitHub Packages. Fixed in e6acf2212: the guide states the opt-in rule, the not applicable result, and that a user-level source alone does not opt a checkout in. Both table rows include the undeclared case, the `--fix` section is limited to repos that declare the feed, the timewarp-nuru example is removed, and readme.md:17 is qualified. The text matches ResolveIfDeclared, RunAsync and FixAsync.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:82

Violation, constructed. ResolveIfDeclared reads only ResolvedPackageFeeds and drops PackageFeedsResolution.Error. Trigger (constructed): checkVersionConfig.feeds holds an unknown or empty value such as "github-package"; no org repo checkout read in round 1 has one. Impact: both checks pass as not applicable, so doctor hides the typo, though `dev check-version` and `dev release` still refuse it. Fix: when Error is not null, return a warning or failure that carries the resolver's error text. Recurrence: a doctor test with an invalid feeds value. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta since round 1 (bc151f3af to 22c2632e4). Outside the kanban kitchen it changes only source/timewarp-nuru-devcli/dev-doctor.md and source/timewarp-nuru-devcli/readme.md; no code or test changed.

Checked each new sentence against dev-doctor-nuget-checks.cs. The opt-in rule matches ResolveIfDeclared, which looks for the source in the checkout's nuget.config and then for github-packages in the resolved feeds. The not applicable pass matches both RunAsync methods. The `--fix` text matches FixAsync, which does nothing for an undeclared feed and writes nothing when the checkout clears the source. The two table rows and the readme row carry the same condition. A search of the other Markdown files outside kanban for GitHub Packages found no other text that describes the doctor checks as unconditional.

The recorded Results cover the documentation fix. The restatement matches the task. Conclusion: M1 is fixed, M2 stays wontfix, and there are no new findings.
