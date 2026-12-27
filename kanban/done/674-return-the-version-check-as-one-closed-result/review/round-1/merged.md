# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0121c655645aa9bb39dc0281f334f7021a540b1d..f7bd9c548e3dd7990479dd2a69afc702ea3ab9f3
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:228

Opportunity (documentation drift, produced trigger). The change deletes CheckVersionAbort, CheckVersionCommand.Handler.LastCheckVersionOutcome and Handler.GitHubPackageFeedUnreadableException, and replaces the NuGetOrgLookupFailed, GitHubPackagesUnreadable, InvalidInput and NotRun enum members. migration-notes.md still tells consumers with their own release pipeline to call CheckVersionAbort.FormatAbortReason(handler.LastCheckVersionOutcome, ...), and readme.md:37 still lists CheckVersionAbort. Trigger: six org repos call exactly that in tools/dev-cli/endpoints: timewarp-architecture (workflow-template-release.cs:88), timewarp-terminal (workflow.release.cs:121), timewarp-multiavatar (workflow-command.release.cs:128), timewarp-ramani (workflow-command.release.cs:130), timewarp-contracts (workflow-release-command.cs:130) and timewarp-state (workflow/release-pipeline.cs:202). Impact: each fails to compile on its next DevCli bump, and the notes point at a deleted API. The break itself is fine; the missing replacement is the problem. Fix: under 'Next release after 4.0.0-beta.31', document the removal and the replacement call (CheckVersionService.CheckAsync, then switch on CheckVersionOutcome) and that a behind version now fails. Mark the beta.8 instruction as superseded, update readme.md:37 (and the 'three-state' wording in its check-version row), and add a changelog entry. AbortReason is currently null for AlreadyReleased, so a consumer that does not include release/*.cs must repeat that mapping. Setting it to 'version already released' in the service gives every refusal a reason and lets the notes show one line. Recurrence: the consumer smoke build in tw-nuru-verify.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:197

Opportunity (documentation drift). The releasing guide does not describe the new behind refusal. Step 2/6 says None and Partial both proceed and 'only All aborts', and that it runs the standalone check-version gate directly; it now calls CheckVersionService and also aborts on Behind. Guard 7 (line 72) lists only None, All and Partial. The Partial-publish resume section says a tagged same-commit resume passes. Trigger: resuming or retrying symbols for beta.N after beta.N+1 is published on a declared feed. Impact: the operator follows the guide and hits a refusal it says cannot happen. Fix: add Behind to guard 7 and Step 2/6, say in the resume section that a resume is refused once a higher version is on a declared feed, and correct the 'runs the standalone gate directly' wording.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs:251

Opportunity (lost coverage). The old test asserted that the abort reason for a nuget.org lookup failure does not say 'already released'. That assertion was deleted with CheckVersionAbort and nothing replaces it: no test under tests/timewarp-nuru-tests/devcli checks AbortReason for the HttpRequestException path (check-version-outcome.cs:102-107), and no test runs a LookupFailed result through ReleasePipeline.CheckVersionGate. Trigger: nuget.org answers 503 during the release job. Impact: a wrong or missing abort line there, the defect task 536 fixed, would pass the suite. Fix: add a service-level case with NuGetOrg returning 503 that expects LookupFailed and an AbortReason naming nuget.org, and assert that CheckVersionGate returns that reason. Recurrence: that test.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/endpoints/release-command.cs:149

Opportunity. The one place that prints guard failures checks guardVerdict.Reason?.StartsWith("Error:") to decide whether to add the prefix, because CheckVersionResult.Error already carries 'Error: ' while every other guard reason does not. Impact: a display convention is recovered from text, and a future reason can print a doubled or missing prefix. Fix: keep CheckVersionResult.Error free of the prefix (including the text built from FormatUnknownRefusal), let CheckVersionReport.Write and the guard loop each add it, and delete the StartsWith branch. Recurrence: one owner for the prefix.

## Reviewer summary

Round 1 review of task 674 at f7bd9c548. The code does what the card asks. One CheckVersionService returns the six outcomes, and check-version, dev release and the release job all switch on it. A version behind the highest published one now fails, including when a partial push or pinned symbol retry would otherwise apply. The dev release guards are an ordered list with one loop that prints and sets the exit code. I found no behavior bug and no misread of the task.

Four findings are open: three suggestions and one nit.
- M1: the change deletes CheckVersionAbort and the handler's LastCheckVersionOutcome and GitHubPackageFeedUnreadableException properties. The migration notes still tell consumers to call them, and six org repos do, so they stop compiling on their next DevCli bump with no replacement documented.
- M2: the releasing guide does not mention the new "behind" refusal and still says only All aborts in Step 2/6.
- M3: the only assertion on the nuget.org lookup-failure abort reason was removed without a replacement.
- M4 (nit): the shared guard loop checks whether the text starts with "Error:" to decide whether to add that prefix.

I ran no build, test or audit and relied on the recorded Results, which cover the change. Two targeted read-only checks were made. I queried nuget.org version lists for the TimeWarp.Nuru packages, to see whether a stray higher version would make the new check block this repo's 4.0.0-beta.32 release; the newest TimeWarp.Nuru, DevCli and Analyzers versions listed are 4.0.0-beta.31, so it would not. I also searched the org repos for callers of the removed API, which produced M1.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
