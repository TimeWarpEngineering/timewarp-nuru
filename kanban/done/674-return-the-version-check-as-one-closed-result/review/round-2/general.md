# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f7bd9c548e3dd7990479dd2a69afc702ea3ab9f3..8f0e7db83c6f484e803f58f28d8720479413bbd3
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:16

Opportunity (documentation drift, produced trigger). The migration notes and readme pointed consumers at the deleted CheckVersionAbort and handler properties, which six org repos call. Fixed: the notes for the next release after 4.0.0-beta.31 name the removed API and the replacement, the older instruction is marked superseded, and custom-release-pipelines.md gives a working CheckAsync and switch example. The readme rows and changelog are updated. The service now sets AbortReason to 'version already released' for AlreadyReleased, so every refusal has a reason.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/releasing.md:75

Opportunity (documentation drift). The releasing guide did not describe the Behind refusal. Fixed: guard 7, Step 2/6 and the Partial-publish resume section now say that a higher version on a declared feed stops the release, including a tagged resume or symbol retry. Step 2/6 correctly says the job calls CheckVersionService.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs:251

Opportunity (lost coverage). No test checked the abort reason for a nuget.org lookup failure. Fixed: Nuget_org_outage_aborts_the_release_with_the_lookup_reason returns a 503 and expects LookupFailed with a reason that names nuget.org and does not say 'already released'. It also expects the same reason from ReleasePipeline.CheckVersionGate and a single Error prefix. The recorded run passed 18 tests in this file.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/endpoints/release-command.cs:149

Opportunity. The guard loop checked whether a reason started with 'Error:' to decide on the prefix. Fixed: CheckVersionResult.Error and FormatUnknownRefusal no longer carry the prefix, CheckVersionReport.Write and the guard loop each add it, and the StartsWith branch is deleted. A search found no Fail or Failed call that still passes a prefixed reason.

## Reviewer notes

Reviewed the delta since round 1: fix commit df4ef3570 and the merge of origin/master in acf048560. Read the final check-version-outcome.cs, package-feed-lookup.cs, check-version-command.cs, release-command.cs, release-command.guards.cs and release-pipeline.cs, plus the changed tests and docs.

Correctness: every refusal outcome (AlreadyReleased, LookupFailed, NoPackages, Behind) now has an AbortReason. CheckVersionGate lets AlreadyReleased through only when the pinned version matches. Behind is decided before the publish state, so a partial push or symbol retry cannot bypass it. Moving the prefix to the print sites leaves no doubled or missing 'Error:' in the guard loop or the report.

Merge: the changelog keeps the 670 and 674 entries. The migration notes keep master's Describe and .github/actions notes and compact include line, along with this task's custom pipeline text. The 672 change to RunAttestationPolicyStepAsync is applied at the release pipeline call site, and its attestation refusal text carries no prefix, so it prints correctly through the shared guard loop.

Task fit: the code matches the card and the implementer restatement, with no misread. The recorded Results cover the fixes and the merge. No gate was run and no targeted build or test command was needed. Conclusion: M1 to M4 are fixed and there are no new findings.
