# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: dac974d90c4cf22604234296add4c4e0d1438575..09cee552297a647c3bcdb4851a6bb7049094434f
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.publish.cs:65

Violation, now fixed. The resumed release never pushed the missing symbol package, because the NuGet client skips the companion .snupkg when the .nupkg push gets a 409 under --skip-duplicate. The fix pushes the .nupkg with WithNoSymbols, then pushes the matching .snupkg explicitly when the file exists, and throws on a nonzero exit before the notification. In the client, an explicit .snupkg path goes through PushSymbolsPath, which does not depend on the .nupkg result and falls back to the same API key. On a feed with no symbol endpoint the explicit push does nothing and exits 0, so such feeds do not regress. The migration note now requires .snupkg files in the CI artifact. Tests against a loopback v3 feed cover a 409 retry, a first publish that sends symbols once, and rejected symbols that prevent the notification. Targeted command for this one suspected bug: ilspycmd on NuGet.Protocol PackageUpdateResource and NuGet.Commands PushRunner from SDK 11.0.101, to confirm how an explicit .snupkg push is routed.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs:54

Opportunity, now fixed. No test covered the pipeline step that turns a Match tag pin into permission to continue. Two new tests call ReleasePipeline.RunAsync in a temporary git repository with a fully published version and attestation off. With v1.2.3 at HEAD the output reaches Step 3/6. Without the tag it stops at Step 2/6 with the already-released message. Removing the pin assignment, or also setting it for NoTag, would now fail a test.

## Reviewer summary

Round 2 review of task 652 at 09cee5522, covering the changes since round 1. Both earlier findings are fixed and I found nothing new, so the disposition is clean.

M1: the pipeline now pushes each .nupkg without its symbols, then pushes the matching .snupkg as a separate --skip-duplicate push. A rerun at the tagged commit therefore uploads missing symbols even when the feed answers 409 for the package. A failed symbol push stops the release before the notification. I confirmed this by reading the decompiled NuGet client from SDK 11.0.101, not by a live upload.

M2: new tests run the whole pipeline with and without the version tag at HEAD. The tagged run reaches Step 3 and the untagged run is refused at Step 2.

I ran no build, tests or audit. The recorded results cover the change: the build passed, all 9 pipeline tests passed, and the audit passed with two warnings. The implementer restatement matches the task, so there is no misread to record. I added the review disposition to Results in work.md and left it unstaged.

Follow-ups: 
- No live symbol upload to NuGet.org has been tried. 
- A repo that adopts the shared pipeline must include .snupkg files in its CI Packages-* artifact, because a missing symbol file is skipped without a message. The migration note states the requirement. timewarp-state's workflow currently uploads only .nupkg files in the artifact step I saw. 
- The branch was 24 commits behind master at the start of this review.
