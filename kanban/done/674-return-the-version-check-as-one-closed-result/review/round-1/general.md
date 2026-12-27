# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0121c655645aa9bb39dc0281f334f7021a540b1d..f7bd9c548e3dd7990479dd2a69afc702ea3ab9f3
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/migration-notes.md:228

Opportunity (documentation drift, produced trigger). The change deletes CheckVersionAbort, CheckVersionCommand.Handler.LastCheckVersionOutcome and Handler.GitHubPackageFeedUnreadableException, and replaces the NuGetOrgLookupFailed, GitHubPackagesUnreadable, InvalidInput and NotRun enum members. migration-notes.md still tells consumers with their own release pipeline to call CheckVersionAbort.FormatAbortReason(handler.LastCheckVersionOutcome, ...), and readme.md:37 still lists CheckVersionAbort. Trigger: six org repos call exactly that in tools/dev-cli/endpoints: timewarp-architecture (workflow-template-release.cs:88), timewarp-terminal (workflow.release.cs:121), timewarp-multiavatar (workflow-command.release.cs:128), timewarp-ramani (workflow-command.release.cs:130), timewarp-contracts (workflow-release-command.cs:130) and timewarp-state (workflow/release-pipeline.cs:202). Impact: each fails to compile on its next DevCli bump, and the notes point at a deleted API. The break itself is fine; the missing replacement is the problem. Fix: under 'Next release after 4.0.0-beta.31', document the removal and the replacement call (CheckVersionService.CheckAsync, then switch on CheckVersionOutcome) and that a behind version now fails. Mark the beta.8 instruction as superseded, update readme.md:37 (and the 'three-state' wording in its check-version row), and add a changelog entry. AbortReason is currently null for AlreadyReleased, so a consumer that does not include release/*.cs must repeat that mapping. Setting it to 'version already released' in the service gives every refusal a reason and lets the notes show one line. Recurrence: the consumer smoke build in tw-nuru-verify.

### M2 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:197

Opportunity (documentation drift). The releasing guide does not describe the new behind refusal. Step 2/6 says None and Partial both proceed and 'only All aborts', and that it runs the standalone check-version gate directly; it now calls CheckVersionService and also aborts on Behind. Guard 7 (line 72) lists only None, All and Partial. The Partial-publish resume section says a tagged same-commit resume passes. Trigger: resuming or retrying symbols for beta.N after beta.N+1 is published on a declared feed. Impact: the operator follows the guide and hits a refusal it says cannot happen. Fix: add Behind to guard 7 and Step 2/6, say in the resume section that a resume is refused once a higher version is on a declared feed, and correct the 'runs the standalone gate directly' wording.

### M3 — Severity: suggestion — Status: open

- Location: tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs:251

Opportunity (lost coverage). The old test asserted that the abort reason for a nuget.org lookup failure does not say 'already released'. That assertion was deleted with CheckVersionAbort and nothing replaces it: no test under tests/timewarp-nuru-tests/devcli checks AbortReason for the HttpRequestException path (check-version-outcome.cs:102-107), and no test runs a LookupFailed result through ReleasePipeline.CheckVersionGate. Trigger: nuget.org answers 503 during the release job. Impact: a wrong or missing abort line there, the defect task 536 fixed, would pass the suite. Fix: add a service-level case with NuGetOrg returning 503 that expects LookupFailed and an AbortReason naming nuget.org, and assert that CheckVersionGate returns that reason. Recurrence: that test.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-nuru-devcli/content/any/endpoints/release-command.cs:149

Opportunity. The one place that prints guard failures checks guardVerdict.Reason?.StartsWith("Error:") to decide whether to add the prefix, because CheckVersionResult.Error already carries 'Error: ' while every other guard reason does not. Impact: a display convention is recovered from text, and a future reason can print a doubled or missing prefix. Fix: keep CheckVersionResult.Error free of the prefix (including the text built from FormatUnknownRefusal), let CheckVersionReport.Write and the guard loop each add it, and delete the StartsWith branch. Recurrence: one owner for the prefix.

## Reviewer notes

Compared the diff with the merge base for check-version-command.cs, check-version-outcome.cs, release-command.cs, release-command.guards.cs and release-pipeline.cs, plus the three changed test files, and checked it against the task and the implementer's restatement. The restatement matches the task, so there is no misread to record.

Correctness: CheckAsync keeps the old order of checks (feeds, packages, id grammar, version, lookups) and fails closed on HTTP errors and on an unreadable GitHub feed. The behind comparison uses the highest version over all packages and declared feeds and runs before the partial and all classification, so a behind version cannot pass as a partial push or a pinned symbol retry. Null versions are caught before any dereference. The release job no longer reads Environment.ExitCode for this step. The release guards keep their previous order, messages and exit codes. The skipped-run and attestation-mode lines go through a notes list and are printed before the verdict, so they now appear when the guard finishes and not while it walks.

Minor behavior differences I accept: the no-packages message no longer mentions --package because dev release shares it, the configured-package nudge is not printed when a lookup fails, and the release job no longer prints that nudge. If GitHub Packages is unreadable while nuget.org lists the version, the behind check sees only nuget.org. That can matter only for a pinned symbol retry in a repo declaring both feeds, and the dev.jsonc search showed no org repo that declares both.

Tests: the new cases cover behind for a higher prerelease, a stable release and a new major, behind over a pinned retry, and the highest version across packages. The edited 'already released' case changed its input because beta.16 above beta.15 is now behind, which is the change the card asks for and not a weakened check. One assertion was dropped without a replacement (M3).

Consumers and docs: the removed handler API is used by six org repos and is still recommended in the migration notes (M1), and the releasing guide misses the new refusal (M2). The recorded Results cover the build, the five affected test files and the audit. I did not rerun them.
