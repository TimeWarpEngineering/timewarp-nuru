# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6138ddc05a2795f97dcf246aae47d958f0f74bb4..10984e75f8bb6951cdd567c17f65a7b960ecb889
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-dev-binary-check.cs:25

Violation. Adding global.json to RootInputs creates a stale warning that the check's own remedy may not clear. Trigger (produced): a pull or edit makes global.json newer than ./bin/dev without changing the build output, for example adding the `test.runner` block that six org repos carry, or changing the pin while the same installed SDK is still selected. self-install runs `dotnet publish`, whose incremental build does not treat global.json as an input, so native compilation is skipped and ./bin/dev keeps its old write time. Evidence: one targeted probe, run to check this suspected bug: `dotnet publish tools/dev-cli/dev.cs -o bin` on a one-line AOT runfile in a temp folder with the same three root files. After touching global.json, the republish printed no `Generating native code` and bin/dev kept its first timestamp, older than global.json. After touching Directory.Packages.props or Directory.Build.props, it did regenerate and the timestamp moved. Impact: `dev doctor --fix` reports that it ran self-install, the re-check still warns, and the warning stays until something else forces a rebuild. Fix: after a successful publish, have self-install set the write time of the installed binary (bin/dev, or bin/dev.exe on Windows) to now, in source/timewarp-nuru-devcli/content/any/endpoints/self-install-command.cs. That covers both the printed remedy and --fix, and also non-compiled files under tools/dev-cli such as telemetry.md. State the reason in the Design region. Recurrence: put the timestamp step in a small helper and add a test that a binary older than global.json passes DevBinaryDoctorCheck after the helper runs.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-dotnet-checks.cs:51

Opportunity. The failure branch still assumes a version was requested. Trigger: global.json has no sdk.version and `dotnet --version` exits non-zero, for example on a machine with only the .NET runtime; six org repos (timewarp-jaribu and timewarp-build-tasks among them) have such a global.json. Before this change that file stopped at the parse failure, so this path is newly reachable for it; a repo with no global.json already reached it. A targeted probe of the dotnet host with unpinned files, run to check this branch, exited 155 for an unpinned file whose `sdk.paths` finds no SDK. Impact: the output reads `no installed SDK satisfies global.json : ...` with the remedy `install a .NET SDK global.json accepts ()`, which blames a version request that does not exist. Fix: when requested is null, say `dotnet found no usable SDK: <first line>` with the remedy `install the .NET SDK: https://dotnet.microsoft.com/download`, and keep the current text for a pinned version. Recurrence: move the message choice into a pure static method and test it with a null and a non-null request.

## Reviewer summary

Round 1 review of 10984e75f. Both card items are implemented as asked, and the implementer's goal restatement matches the task, so there is no misread to record. A valid global.json without sdk.version now passes, malformed JSON still fails, and the three root files now count toward the stale-binary check.

Two findings are open. M1 (bug): when global.json is the newer file, the fix that doctor offers can leave the warning in place. The republish skips the native build and ./bin/dev keeps its old timestamp, so `dev doctor --fix` and `./bin/dev self-install` can run without clearing it. M2 (suggestion): when `dotnet --version` fails and no version was requested, the failure text has blanks, such as "accepts ()".

I did not run the build, the test suite or the audit; I relied on the recorded results (build passed, 15 doctor tests passed, audit 47 passed and 0 failed). I ran two targeted probes in temp folders. One ran `dotnet --version` against several unpinned global.json files, to check how the host treats them. The other ran `dotnet publish` on a one-line AOT runfile after touching each root input, to check whether the binary's timestamp moves. I removed the publish probe's folder and its runfile cache entry; the small temp folder from the first probe, holding one global.json, is still under /tmp.

I added a short Review note to work.md. Disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2
