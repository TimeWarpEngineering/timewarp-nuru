# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3db66904afde617fa650c38fbc9dae84b027e208..bc151f3afdf53e341b4143889110d2764748413f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/dev-doctor.md:59

Opportunity (documentation drift). dev-doctor.md still describes both nuget checks as unconditional. Trigger (produced): run `dev doctor` in timewarp-nuru, or in any repo whose dev.jsonc and nuget.config do not declare GitHub Packages. Both checks now pass as not applicable, but the table row at line 59 says the source check warns whenever the feed is not on the effective source list, and the row at line 60 says the credential check passes only when a credential is found. The `What --fix does` section also says that when the checkout's nuget.config clears the feed "(timewarp-nuru's does)" the check warns. That is now false for timewarp-nuru, which has a <clear /> and declares only nuget.org. Impact: the guide does not say how a repo opts in, and its named example is wrong. Fix: in dev-doctor.md, say that both checks apply only when checkVersionConfig.feeds includes github-packages or the checkout's own nuget.config lists the source, that they otherwise pass as not applicable, and that a user-level source alone does not opt a checkout in. Remove the timewarp-nuru example or limit the sentence to a checkout that declares the feed. In source/timewarp-nuru-devcli/readme.md:17, qualify "the TimeWarp GitHub Packages source and a credential" with "when the repo declares that feed". Recurrence: none proposed; this is prose that code does not check.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:82

Violation, constructed. ResolveIfDeclared reads only ResolvedPackageFeeds and drops PackageFeedsResolution.Error. Trigger (constructed): checkVersionConfig.feeds holds an unknown or empty value such as "github-package"; no org repo checkout I read has one. The resolver returns None with an error, so both checks pass with "this checkout does not declare GitHub Packages". The Design region of check-version-config.cs calls such a value a configuration error, never a silent fallback. Impact: doctor hides the typo, though `dev check-version` and `dev release` still refuse it. Fix: when Error is not null, return a warning or failure that carries the resolver's error text. Recurrence: a doctor test with an invalid feeds value. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the diff from 3db66904a to bc151f3af against the card, the implementer restatement and the recorded Results. Also read the code it reaches: PackageFeedsResolver, DevCliConfigLocator, RepoConfigService, the doctor runner's exception handling, and the DevCli docs.

Correctness: ResolveIfDeclared looks at the checkout's nuget.config without the user config, then at the selected dev.jsonc, and only then resolves the merged source list. The existing <clear /> handling, stored credential lookup and remedies therefore still apply to declared feeds. The not applicable result returns before any token lookup, and FixAsync has the same guard, so --fix cannot add a source to a checkout that did not opt in. A malformed dev.jsonc throws, and the runner turns that into a failed check, not a crash.

Tests: they cover default feeds with and without a clear while a user source exists, a declared feed with a missing source, a declared feed cleared by the checkout, and a source added after a clear that uses the credential stored in the user config. Existing tests were moved to a checkout that declares the feed, which matches the approved contract change; no assertion was weakened.

Consumers: among the local org master checkouts, Roslynk and timewarp-ganda declare the feed and keep both checks.

Conclusion: the behavior matches the approved decision. The shipped doctor guide still describes the old behavior (M1, open). An invalid feeds value is reported as not declared (M2, constructed, wontfix).
