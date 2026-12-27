# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 10984e75f8bb6951cdd567c17f65a7b960ecb889..a477412d0488ec857d8d107d8d8cbc606ebe5452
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/endpoints/self-install-command.cs:99

Violation, now fixed. A newer global.json raised a stale warning that self-install could not clear, because the incremental publish skipped the native build and kept the old write time. Self-install now calls DevBinaryDoctorCheck.MarkInstalled(repoRoot) after a successful publish, which sets the write time of bin/dev (bin/dev.exe on Windows) to now. The failure path returns before that call, so a failed publish does not hide a stale binary. The Design region states the reason. The test Successful_install_clears_a_stale_global_json_warning covers warn, then MarkInstalled, then pass.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-dotnet-checks.cs:62

Opportunity, now fixed. The SDK failure text blamed a version request that did not exist when global.json had no sdk.version. The pure method SdkResolutionFailure now returns 'dotnet found no usable SDK' with a general install remedy when no version was requested, and keeps the earlier text for a pinned version. The test Sdk_failure_names_global_json_only_when_a_version_was_requested pins both messages and both remedies.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/endpoints/self-install-command.cs:99

Opportunity. The recorded validation does not cover the line that applies the M1 fix. Trigger (produced): `dev build` only packs the DevCli content without compiling it, and doctor-03-checks.cs does not compile self-install-command.cs, so neither listed command compiles or runs the MarkInstalled call. Impact: a reader of the record cannot tell that self-install was built with the fix. Fix: list a `dev self-install` run under How to validate. Recurrence: CI already compiles this file on every run through `dotnet run --file tools/dev-cli/dev.cs`. Wontfix, decided by the reviewer: the installed bin/dev was built after the fix, contains the new M2 message text, and has a slightly later write time than the native build output it was copied from, which is consistent with MarkInstalled having run. Another fix pass would change only the record.

## Reviewer summary

Round 2 reviewed the fix commit 2d5f8e3aa at branch tip a477412d0. Both round 1 findings are fixed and nothing is open.

M1: after a successful publish, self-install now sets the write time of ./bin/dev to the current time. The stale warning therefore clears even when the incremental publish reused the old binary. A new test covers a binary older than global.json going from warn to pass. M2: the SDK failure text now depends on whether a version was requested, and a test pins both messages. The implementer's goal restatement still matches the task, so there is no misread to record.

I recorded one new nit, M3, as wontfix. The commands listed under How to validate do not compile self-install-command.cs, the file that makes the M1 fix take effect. I accepted it because the installed bin/dev contains the new code and CI compiles that file on every run.

I did not run the build, tests or audit. I relied on the recorded results: build passed, 17 doctor tests passed, and the audit had 47 passes and 0 failures. My own checks were read-only: the diff, the project files that include these sources, a text search of the installed binary, and file timestamps. Nobody has recorded an end-to-end run of touching global.json, running self-install and then running doctor.

I added the round 2 result and the disposition (accepted-exceptions, M3) to Results in work.md.
