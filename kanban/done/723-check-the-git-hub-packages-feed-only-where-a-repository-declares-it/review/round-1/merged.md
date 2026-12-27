# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3db66904afde617fa650c38fbc9dae84b027e208..bc151f3afdf53e341b4143889110d2764748413f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/dev-doctor.md:59

Opportunity (documentation drift). dev-doctor.md still describes both nuget checks as unconditional. Trigger (produced): run `dev doctor` in timewarp-nuru, or in any repo whose dev.jsonc and nuget.config do not declare GitHub Packages. Both checks now pass as not applicable, but the table row at line 59 says the source check warns whenever the feed is not on the effective source list, and the row at line 60 says the credential check passes only when a credential is found. The `What --fix does` section also says that when the checkout's nuget.config clears the feed "(timewarp-nuru's does)" the check warns. That is now false for timewarp-nuru, which has a <clear /> and declares only nuget.org. Impact: the guide does not say how a repo opts in, and its named example is wrong. Fix: in dev-doctor.md, say that both checks apply only when checkVersionConfig.feeds includes github-packages or the checkout's own nuget.config lists the source, that they otherwise pass as not applicable, and that a user-level source alone does not opt a checkout in. Remove the timewarp-nuru example or limit the sentence to a checkout that declares the feed. In source/timewarp-nuru-devcli/readme.md:17, qualify "the TimeWarp GitHub Packages source and a credential" with "when the repo declares that feed". Recurrence: none proposed; this is prose that code does not check.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:82

Violation, constructed. ResolveIfDeclared reads only ResolvedPackageFeeds and drops PackageFeedsResolution.Error. Trigger (constructed): checkVersionConfig.feeds holds an unknown or empty value such as "github-package"; no org repo checkout I read has one. The resolver returns None with an error, so both checks pass with "this checkout does not declare GitHub Packages". The Design region of check-version-config.cs calls such a value a configuration error, never a silent fallback. Impact: doctor hides the typo, though `dev check-version` and `dev release` still refuse it. Fix: when Error is not null, return a warning or failure that carries the resolver's error text. Recurrence: a doctor test with an invalid feeds value. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 reviewed the DevCli doctor change that limits the GitHub Packages source and credential checks to checkouts that declare the feed. The code does what the card asks: both checks run only when checkVersionConfig.feeds resolves to GitHub Packages or the checkout's own nuget.config lists the TimeWarp source. The Design sentence about missing credentials is corrected. The implementer restatement matches the task, so there is no misread to record.

One finding is open. M1 (suggestion): dev-doctor.md still describes the old unconditional checks, and it names timewarp-nuru as a repo that gets the warning, which it no longer does. M2 (nit) is recorded as wontfix because its trigger is constructed: a typo in "feeds" now reads as "not applicable".

I ran no build, tests or audit. The recorded Results cover them: the build is clean, all 18 tests in the focused doctor file pass, and the audit has 0 failures and 3 warnings. I read the feed declarations in the local master checkouts of the org repos. Roslynk (feeds: github-packages) and timewarp-ganda (nuget.config source) still get both checks. The other repos I listed become not applicable. I wrote no kitchen files; the review disposition line in Results waits for the round that closes M1.

## Reviewer detail

fix pass needed for open findings M1
