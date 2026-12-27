# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: dac974d90c4cf22604234296add4c4e0d1438575..09cee552297a647c3bcdb4851a6bb7049094434f
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/release/release-pipeline.publish.cs:65

Violation, now fixed. The resumed release never pushed the missing symbol package, because the NuGet client skips the companion .snupkg when the .nupkg push gets a 409 under --skip-duplicate. The fix pushes the .nupkg with WithNoSymbols, then pushes the matching .snupkg explicitly when the file exists, and throws on a nonzero exit before the notification. In the client, an explicit .snupkg path goes through PushSymbolsPath, which does not depend on the .nupkg result and falls back to the same API key. On a feed with no symbol endpoint the explicit push does nothing and exits 0, so such feeds do not regress. The migration note now requires .snupkg files in the CI artifact. Tests against a loopback v3 feed cover a 409 retry, a first publish that sends symbols once, and rejected symbols that prevent the notification. Targeted command for this one suspected bug: ilspycmd on NuGet.Protocol PackageUpdateResource and NuGet.Commands PushRunner from SDK 11.0.101, to confirm how an explicit .snupkg push is routed.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs:54

Opportunity, now fixed. No test covered the pipeline step that turns a Match tag pin into permission to continue. Two new tests call ReleasePipeline.RunAsync in a temporary git repository with a fully published version and attestation off. With v1.2.3 at HEAD the output reaches Step 3/6. Without the tag it stops at Step 2/6 with the already-released message. Removing the pin assignment, or also setting it for NoTag, would now fail a test.

## Reviewer notes

Reviewed the fix delta since round 1 (e5e8e7047): the push stage, the migration note and the pipeline tests, plus the surrounding pipeline code and the recorded results. The push order, failure handling and single notification are correct. The no-symbols option stops a first publish from sending symbols twice, and the first-publish test asserts exactly one package upload and one symbol upload. The explicit symbol push works on NuGet.org-style feeds and does nothing on feeds without a symbol endpoint. The tag tests exercise the real decision in the pipeline and restore the working directory, environment variables and exit code. The test file is already on the standalone list, so changing the process working directory does not affect the multi-mode run. No check was weakened. The implementation matches the task and the implementer restatement: a matching tag continues and an untagged run is still refused. M1 and M2 are fixed, with no new findings.
