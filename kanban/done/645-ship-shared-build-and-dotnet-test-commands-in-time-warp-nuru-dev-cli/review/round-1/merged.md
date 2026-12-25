# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e2706345f73aa6e7e59deff81f29c343e05ca125..6e8c2e7c7b9ae0032cafa372d1bcb4671165ead2
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:61

Opportunity. The consumer check does not compile the two new opt-in sources. That project builds shipped DevCli content under a consumer's settings (CA1812 on, no .editorconfig, newer TimeWarp.SourceGenerators), and it already includes test/*.cs and jaribu-dev-test-runner.cs for that reason. build/build-command.cs and test-runners/dotnet-dev-test-runner.cs are compiled only by the devcli test runfiles, which suppress CA1812 and use the repo .editorconfig. Trigger (produced): a later edit or a newer generator adds a diagnostic in either file, as happened in tasks 558, 573 and 637. Impact: Nuru CI stays green and the first consumer to switch (timewarp-build-tasks 039) gets the build error. Both files compile cleanly there today: I built only this project in a scratch export with both files wired in, to check a suspected CA1812 failure, using `dotnet build -v minimal`, and it succeeded. Fix: add Compile items for $(NuruDevCliContentDirectory)build/build-command.cs and $(NuruDevCliContentDirectory)test-runners/dotnet-dev-test-runner.cs, and construct DotNetDevTestRunner as well as JaribuDevTestRunner in tests/devcli-consumer-check/dev-test-runners.cs (for example, choose on a TestCommand property) so CA1812 is satisfied for both. Recurrence: the consumer check in the workflow.yml samples stage then covers both files.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: changelog.md:10

Opportunity. The [Unreleased] Added section has no entry for this feature, although the earlier shared DevCli features (dev test, dev audit, dev benchmark, config discovery) each have one. Trigger (produced): a repository maintainer reads the changelog for 4.0.0-beta.31 to decide whether to switch. Impact: the opt-in build command and the dotnet test runner are not announced. Fix: add one DevCli bullet that names the opt-in `dev build [--verbose]`, DotNetDevTestRunner with --filter-class, and the readme section on switching. Recurrence: none proposed; this is a judgment call for each feature.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:8

Opportunity. The package Description lists the shipped commands as 'clean, self-install, check-version, release, audit, doctor, benchmark, test' and leaves out build, which this change ships. The opt-in test command is listed, so being opt-in is not the reason. Trigger (produced): the beta.31 package metadata on the feed. Impact: the package listing is out of date. Fix: add build to the list. Recurrence: none proposed.

## Reviewer summary

Round 1 review of task 645 at 6e8c2e7c7. The shared `dev build` command and the `dotnet test` runner work as the task asks. I found no bugs, one suggestion and two nits, all small and all open, so this goes back for a fix pass.

The implementer's restatement matches the original task, so there is no misread to record. Both sources sit outside the package's default compile globs, so existing consumers keep their own routes. The timewarp-ganda follow-up (task 934) exists. The version bump to 4.0.0-beta.31 is right, because v4.0.0-beta.30 is already tagged.

I ran two targeted checks in scratch folders, which I have since removed:
- **Class filter across several test projects:** I ran `dotnet test --configuration Release -- --filter-class Example.LoginTests` on a throwaway two-project Jaribu solution. I suspected that a project with no matching test would fail the whole run, since muundo, ramani and taratibu have several test projects. It does not: the run exits 0 when one project matches, and 8 when none do.
- **Consumer compile:** I built only `tests/devcli-consumer-check` in an exported copy, with both new files added as the guide describes. I suspected analyzer errors such as CA1812, which broke consumers before. It built with no analyzer errors.

I did not run the full build, the test suite or the audit. The implementer recorded those as passing in `work.md`.

The main follow-up is M1: the repository's consumer check does not compile the two new files, so a later analyzer break in them would first show up in a consumer. M2 is a missing changelog entry, and M3 is a package description that does not mention `build`. I added a short round 1 note under Results in `work.md`.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
