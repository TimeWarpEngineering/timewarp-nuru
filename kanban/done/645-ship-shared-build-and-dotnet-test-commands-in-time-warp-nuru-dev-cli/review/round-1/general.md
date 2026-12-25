# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e2706345f73aa6e7e59deff81f29c343e05ca125..6e8c2e7c7b9ae0032cafa372d1bcb4671165ead2
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:61

Opportunity. The consumer check does not compile the two new opt-in sources. That project builds shipped DevCli content under a consumer's settings (CA1812 on, no .editorconfig, newer TimeWarp.SourceGenerators), and it already includes test/*.cs and jaribu-dev-test-runner.cs for that reason. build/build-command.cs and test-runners/dotnet-dev-test-runner.cs are compiled only by the devcli test runfiles, which suppress CA1812 and use the repo .editorconfig. Trigger (produced): a later edit or a newer generator adds a diagnostic in either file, as happened in tasks 558, 573 and 637. Impact: Nuru CI stays green and the first consumer to switch (timewarp-build-tasks 039) gets the build error. Both files compile cleanly there today: I built only this project in a scratch export with both files wired in, to check a suspected CA1812 failure, using `dotnet build -v minimal`, and it succeeded. Fix: add Compile items for $(NuruDevCliContentDirectory)build/build-command.cs and $(NuruDevCliContentDirectory)test-runners/dotnet-dev-test-runner.cs, and construct DotNetDevTestRunner as well as JaribuDevTestRunner in tests/devcli-consumer-check/dev-test-runners.cs (for example, choose on a TestCommand property) so CA1812 is satisfied for both. Recurrence: the consumer check in the workflow.yml samples stage then covers both files.

### M2 — Severity: nit — Status: open

- Location: changelog.md:10

Opportunity. The [Unreleased] Added section has no entry for this feature, although the earlier shared DevCli features (dev test, dev audit, dev benchmark, config discovery) each have one. Trigger (produced): a repository maintainer reads the changelog for 4.0.0-beta.31 to decide whether to switch. Impact: the opt-in build command and the dotnet test runner are not announced. Fix: add one DevCli bullet that names the opt-in `dev build [--verbose]`, DotNetDevTestRunner with --filter-class, and the readme section on switching. Recurrence: none proposed; this is a judgment call for each feature.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:8

Opportunity. The package Description lists the shipped commands as 'clean, self-install, check-version, release, audit, doctor, benchmark, test' and leaves out build, which this change ships. The opt-in test command is listed, so being opt-in is not the reason. Trigger (produced): the beta.31 package metadata on the feed. Impact: the package listing is out of date. Fix: add build to the list. Recurrence: none proposed.

## Reviewer notes

Reviewed the full product diff against origin/master, the task spec, the restatement, and the recorded results. Also read the code it reaches: TestCommand, DevTestSession, DevTestSelection, JaribuDevTestRunner, the package props and csproj, the Amuru test builder source, the devcli test props, the standalone test list, and the build and test commands in the timewarp-build-tasks consumer.

Correctness: BuildCommand runs `dotnet build --configuration Release` at the Git root, streams output, and passes on a non-zero exit code. DotNetDevTestRunner places `-- --filter-class <name>` after the SDK options, because Amuru appends extra arguments last. DevTestSession refuses unsupported selection options before the runner starts, and named files fail without starting the suite. A scratch two-project run showed that a class filter exits 0 when only one project matches and 8 when none do, so multi-project solutions work.

Opt-in: both sources are outside the default endpoints and services globs, so existing routes do not collide. The csproj content glob packs them. The guide's Compile items and runner registration compiled in a scratch copy of the consumer check.

Tests: the two new tests assert the command strings, the supported options, and the file refusal, and the file is in the standalone CI list. They do not route `build` through an app or exercise the exit code path in the handler. That path is a few lines and matches existing consumer code, so I did not raise it.

Spec: the comparison, documentation, option name, and ganda follow-up 934 are all present. No misread. No check was silenced or weakened.

Conclusion: no bugs. Three small open items cover the consumer check, the changelog, and the package description.
