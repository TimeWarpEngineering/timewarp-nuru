# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 10984e75f8bb6951cdd567c17f65a7b960ecb889..a477412d0488ec857d8d107d8d8cbc606ebe5452
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/endpoints/self-install-command.cs:99

Violation, now fixed. A newer global.json raised a stale warning that self-install could not clear, because the incremental publish skipped the native build and kept the old write time. Self-install now calls DevBinaryDoctorCheck.MarkInstalled(repoRoot) after a successful publish, which sets the write time of bin/dev (bin/dev.exe on Windows) to now. The failure path returns before that call, so a failed publish does not hide a stale binary. The Design region states the reason. The test Successful_install_clears_a_stale_global_json_warning covers warn, then MarkInstalled, then pass.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-dotnet-checks.cs:62

Opportunity, now fixed. The SDK failure text blamed a version request that did not exist when global.json had no sdk.version. The pure method SdkResolutionFailure now returns 'dotnet found no usable SDK' with a general install remedy when no version was requested, and keeps the earlier text for a pinned version. The test Sdk_failure_names_global_json_only_when_a_version_was_requested pins both messages and both remedies.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/content/any/endpoints/self-install-command.cs:99

Opportunity. The recorded validation does not cover the line that applies the M1 fix. Trigger (produced): `dev build` only packs the DevCli content without compiling it, and doctor-03-checks.cs does not compile self-install-command.cs, so neither listed command compiles or runs the MarkInstalled call. Impact: a reader of the record cannot tell that self-install was built with the fix. Fix: list a `dev self-install` run under How to validate. Recurrence: CI already compiles this file on every run through `dotnet run --file tools/dev-cli/dev.cs`. Wontfix, decided by the reviewer: the installed bin/dev was built after the fix, contains the new M2 message text, and has a slightly later write time than the native build output it was copied from, which is consistent with MarkInstalled having run. Another fix pass would change only the record.

## Reviewer notes

Reviewed the fix delta 2d5f8e3aa against M1, M2 and the task, plus the code it reaches. MarkInstalled runs only after a successful publish and uses the same BinaryPath as the doctor check, so the printed remedy and --fix both clear the warning. The new reference from self-install to DevBinaryDoctorCheck is safe for package consumers, because TimeWarp.Nuru.DevCli.props includes both the endpoints and services folders. This repo's tools/dev-cli compiles the same shared files; its self-install exclude applies only to a local endpoint file that does not exist. The SDK failure split handles both the pinned and unpinned cases and keeps the pinned wording unchanged. The new tests assert real behavior and no existing assertion was loosened in this delta. The recorded results cover the helper, the check and the messages, but not the self-install call itself, which is recorded as M3 (wontfix). Conclusion: M1 and M2 are fixed and nothing is open.
