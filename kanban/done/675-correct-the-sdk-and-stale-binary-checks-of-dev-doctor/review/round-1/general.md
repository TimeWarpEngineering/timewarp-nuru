# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6138ddc05a2795f97dcf246aae47d958f0f74bb4..10984e75f8bb6951cdd567c17f65a7b960ecb889
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-dev-binary-check.cs:25

Violation. Adding global.json to RootInputs creates a stale warning that the check's own remedy may not clear. Trigger (produced): a pull or edit makes global.json newer than ./bin/dev without changing the build output, for example adding the `test.runner` block that six org repos carry, or changing the pin while the same installed SDK is still selected. self-install runs `dotnet publish`, whose incremental build does not treat global.json as an input, so native compilation is skipped and ./bin/dev keeps its old write time. Evidence: one targeted probe, run to check this suspected bug: `dotnet publish tools/dev-cli/dev.cs -o bin` on a one-line AOT runfile in a temp folder with the same three root files. After touching global.json, the republish printed no `Generating native code` and bin/dev kept its first timestamp, older than global.json. After touching Directory.Packages.props or Directory.Build.props, it did regenerate and the timestamp moved. Impact: `dev doctor --fix` reports that it ran self-install, the re-check still warns, and the warning stays until something else forces a rebuild. Fix: after a successful publish, have self-install set the write time of the installed binary (bin/dev, or bin/dev.exe on Windows) to now, in source/timewarp-nuru-devcli/content/any/endpoints/self-install-command.cs. That covers both the printed remedy and --fix, and also non-compiled files under tools/dev-cli such as telemetry.md. State the reason in the Design region. Recurrence: put the timestamp step in a small helper and add a test that a binary older than global.json passes DevBinaryDoctorCheck after the helper runs.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-dotnet-checks.cs:51

Opportunity. The failure branch still assumes a version was requested. Trigger: global.json has no sdk.version and `dotnet --version` exits non-zero, for example on a machine with only the .NET runtime; six org repos (timewarp-jaribu and timewarp-build-tasks among them) have such a global.json. Before this change that file stopped at the parse failure, so this path is newly reachable for it; a repo with no global.json already reached it. A targeted probe of the dotnet host with unpinned files, run to check this branch, exited 155 for an unpinned file whose `sdk.paths` finds no SDK. Impact: the output reads `no installed SDK satisfies global.json : ...` with the remedy `install a .NET SDK global.json accepts ()`, which blames a version request that does not exist. Fix: when requested is null, say `dotnet found no usable SDK: <first line>` with the remedy `install the .NET SDK: https://dotnet.microsoft.com/download`, and keep the current text for a pinned version. Recurrence: move the message choice into a pure static method and test it with a null and a non-null request.

## Reviewer notes

Reviewed the product diff (two DevCli check files, dev-doctor.md and doctor-03-checks.cs) against the task card, the goal restatement and the recorded results, and read self-install, the doctor runner, the path helper and the tools/dev-cli build files. RR-devcli-02 is met: TryReadRequest separates malformed JSON (false) from no version request (true with null), and non-object roots and non-object sdk values no longer throw. A probe of the dotnet host showed it accepts the unpinned shapes the reader now passes. No reference to the old ReadRequest remains outside kanban. RR-devcli-05 is met as the card's smallest fix: the newest of the CLI sources and the three root files is compared with the binary and named in the warning. The new tests cover each root input and the two reader outcomes, no assertion was weakened, and the documentation row matches the code. The recorded validation covers the change. Two problems remain: the offered fix may not clear a warning caused by global.json (M1), and the SDK failure text has blanks when no version was requested (M2).
