# Shared DevCli test command with file arguments and filters

## Description

`TimeWarp.Nuru.DevCli` ships no `test` command. Each repo writes its own, and the ones
checked take no file arguments:

- timewarp-jaribu `tools/dev-cli/endpoints/test-command.cs`: bare `test`, always runs the
  whole CI suite.
- timewarp-nuru `tools/dev-cli/endpoints/test-command.cs`: `test [--phase] [--coverage]`.

The ganda implement brief tells every implementer to run the test files a change touched in
one `./bin/dev test <file1> <file2> ...` call, and says that form runs each Jaribu runfile
alone, one after another. Neither repo implements that. On the timewarp-jaribu task 083 walk
(2026-12-07) the call failed, and the implementer looped `dotnet run --file` over six
runfiles by hand (196s).

Jaribu itself already supports selection: a runfile runs alone, and the runner takes
`--filter`, `--filter-tag`, `--exclude-tag`, `--filter-class` and `--filter-method`. The
dev CLI wrapper does not reach any of it.

Ship one shared `test` command in the DevCli package so every repo that takes the package
gets the same contract.

## Requirements

1. The package ships a `test` command. With no arguments it runs the repo's full suite, as
   each repo's own command does today.
2. `test <file1> <file2> ...` runs only the named test files. Each file runs alone, one
   after another (no parallel launch, so shared projects do not hit MSB3026 file locks).
   The exit code is non-zero when any file fails, and the output names each file and its
   result.
3. Selection options use Jaribu's names and meanings, so nothing has to be translated:
   `--filter`, `--filter-tag`, `--exclude-tag`, `--filter-class`, `--filter-method`.
   `--filter-tag` and `--exclude-tag` repeat. They apply to the full suite and to named files.
4. The command is not tied to Jaribu. Not every repo uses Jaribu; some run other frameworks.
   The package owns the route, the arguments and the options. How a file or the full suite
   is run is supplied by the repo (a runner the repo registers, or repo config). The package
   ships a ready Jaribu runner, since that is what our repos mostly use.
5. A runner that cannot honour an option says so and exits non-zero. It does not silently
   ignore the option and run everything.
6. A repo's existing extras keep working (nuru's `--phase` and `--coverage`). Say in Results
   how a repo adds its own options next to the shared ones.
7. timewarp-nuru's own dev CLI adopts the shared command in this task. timewarp-jaribu
   adopts it in a follow-up task there, after this package version is published.

Size this to what our own repos need. Do not add framework runners nobody here uses.

## Goal (implementer restatement)

Ship one `test` command in the `TimeWarp.Nuru.DevCli` source package so a repo's dev CLI can run
`dev test` (whole suite) or `dev test <file1> <file2> ...` (only those files, one at a time, in
order, with a PASS/FAIL line per file and a non-zero exit when any fails). The command takes
Jaribu's selection options by name (`--filter`, repeatable `--filter-tag` and `--exclude-tag`,
`--filter-class`, `--filter-method`) for both forms. The package owns the route and options but
not how tests run: the repo registers a runner, and the package ships a Jaribu runner. A runner
that cannot honour a passed option refuses the run with a non-zero exit instead of ignoring it.
A repo can keep its own extra options (nuru's `--phase` and `--coverage`).

Acceptance:
- Shared command, runner seam and Jaribu runner live in `source/timewarp-nuru-devcli/content`.
- Unsupported option on the chosen runner: message names it, exit non-zero, nothing runs.
- nuru's `tools/dev-cli` uses the shared command; `dev test`, `--phase`, `--coverage` and the
  `dev workflow` test step still work.
- Tests cover option parsing, serial order, exit code on a failing file, and the refusal.
- Package docs say how a repo opts in, registers its runner and adds its own options.
- `tests/devcli-consumer-check` builds clean with the new content compiled.
- A follow-up task exists in timewarp-jaribu to adopt the new package version.

## Checklist

- [x] Shared `test` command in `source/timewarp-nuru-devcli` with file arguments and the five selection options
- [x] Runner seam so a repo supplies how a file and the full suite run
- [x] Jaribu runner shipped in the package
- [x] An unsupported option fails loudly
- [x] timewarp-nuru `tools/dev-cli` uses the shared command; `--phase` and `--coverage` still work
- [x] Tests for argument and option parsing, serial order, and the exit code on a failing file
- [x] Package docs describe the command and how a repo plugs in its runner
- [x] `cd tests/devcli-consumer-check && dotnet build` is clean before pushing (it compiles the DevCli content without the repo `.editorconfig`, so TWA0023 type-stem naming and other rules the repo silences are errors there; this broke 611's first CI run). Do not suppress rules in the content.
- [x] Follow-up task filed in timewarp-jaribu to adopt the new package version

## Session

- Created: d53b34e6-230e-40f9-ad36-4e7e0ca84aca (2026-12-07)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 31114d14-161a-4459-b7ba-f01866da0260, max-turns 500, Done — 2026-12-08T19:20:37Z
- Review oracle: Grok session 01a25719-dcaa-7d90-8593-6f3660159397 (2026-12-09), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25719-dcaa-7d90-8593-6f3660159397, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-08T19:25:44Z
- Installed ganda changed during this walk: was 12288 bytes 27e28fe65f6bfec274a9943c19848e3f96097203bae5ac82017c27b96b79e600; now 12288 bytes 776b12501ae23c56759e9a11efcc4e7f3c3301c200c784a5b062767f08f4cdf4

## Results

`TimeWarp.Nuru.DevCli` now ships a shared `dev test` command. `dev test` runs the repo's full
suite; `dev test <file1> <file2> ...` runs only those files, each alone and in the order given
(never in parallel), prints a PASS or FAIL line per file and a summary, and exits 1 when any file
fails. A missing file stops the run before anything starts. `--filter`, `--filter-tag`,
`--exclude-tag`, `--filter-class` and `--filter-method` take Jaribu's names and meanings (the two
tag options repeat) and apply to files and to the full suite. The package owns the route and
options; the repo supplies an `IDevTestRunner` in `DevTestRunners.ConfigureRunner`. Each runner
declares the options it supports, and `DevTestSession` refuses any other with the option named,
so no runner can drop one silently. `JaribuDevTestRunner` is ready-made: it runs each runfile with
`dotnet run --file` and maps the tag options to `JARIBU_FILTER_TAG` / `JARIBU_EXCLUDE_TAG`. It
refuses `--filter`, `--filter-class` and `--filter-method`, because Jaribu's `RunAllTests` runfile
mode reads only the tag variables (those three are MTP-adapter options). The command is opt-in
(`$(NuruDevCliContentDirectory)test/*.cs`, plus `test-runners/jaribu-dev-test-runner.cs`): 26 org
repos define their own `test` route and `DevCli.TestCommand`, so compiling it from the build props
would break each of them on the next package bump. timewarp-nuru's dev CLI uses it now. Its own
`test-command.cs` is replaced by a `TestCommand` partial that keeps `--phase` and `--coverage`
(`tools/dev-cli/endpoints/test-command.nuru.cs`) and a runner registration
(`tools/dev-cli/services/nuru-dev-test-runner.cs`). Those two options pick how the full suite
runs, so they refuse named files. `dev workflow` still fails its test stage on a failing suite:
it now checks the exit code, because the shared handler sets it instead of throwing.

**How a repo adds its own options:** declare `internal sealed partial class TestCommand` in its
`tools/dev-cli` with `[Option]` properties (the Nuru generator reads every part) and read them in
`DevTestRunners.ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner)` when
it builds the runner. The full write-up is `source/timewarp-nuru-devcli/dev-test.md`.

Follow-up: timewarp-jaribu task 085 "Adopt the shared DevCli dev test command" (published to
to-do; it waits on a DevCli release that contains this task).

Gates:
- `./bin/dev build`: passed (0 errors, 0 warnings).
- `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs` (the new shared command, run through itself after `self-install`):
  - `tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs`: 12/12 passed. Multi-mode compatible; also in the CI multi assembly.
  - `tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs`: 6/6 passed. Entirely `#if !JARIBU_MULTI`, so it is in `CiTestExcludes` and listed in `tests/ci-standalone/run-standalone-tests.cs`.
- `cd tests/devcli-consumer-check && dotnet build`: passed (0 errors, 0 warnings), with the opt-in test content and the Jaribu runner compiled and a consumer `ConfigureRunner`.
- `./bin/dev deps check`: not run (no package reference changed).

### How to validate

Smoke:
1. `dotnet run --file tools/dev-cli/dev.cs -- self-install`
2. `./bin/dev test --help` lists `*files` (not required) and the five selection options next to `--phase` and `--coverage`.
3. `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs tests/timewarp-nuru-tests/devcli/audit-02-endpoint.cs`
4. `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs --filter-tag NoSuchTag`
5. `./bin/dev test --filter-class Suite`
6. `./bin/dev test --phase multi tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs`

Expect:
- 3: `[1/2]` then `[2/2]`, one after the other, `PASS` for each, `dev test: 2 passed, 0 failed`, exit 0.
- 4: Jaribu skips all 12 tests, the file shows `FAIL ... (exit 1, ...)`, exit 1.
- 5: `the jaribu runner does not support --filter-class. Nothing ran.` and `jaribu supports: --filter-tag, --exclude-tag`, exit 1.
- 6: `--phase and --coverage pick how the full suite runs; drop them when naming test files.`, exit 1.
- CI `dev test` (no files) runs the same `tests/ci-tests/run-ci-tests.cs` with `NURU_CI_PHASE` and coverage as before.

### Review

Round 1, effort 3, roster general (Grok session `01a25719-dcaa-7d90-8593-6f3660159397`). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run.

## Learnings

The goal restatement says the command exists so a repo's dev CLI can run `dev test`. The task opens with shipping that command so every repo that takes the package gets the same contract. The implementation is opt-in, because those repos already own a `test` route. Requirements 1 and 7, and sizing the work to our repos, still hold: the package ships the command, this repo adopts it, and timewarp-jaribu task 085 adopts it after the release. That wording gap is not a finding.

## Review

- Round 1: Done

## Notes

- Source: walk retro of timewarp-jaribu task 083, PR
  https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/78
- Steven 2026-12-07: file the shared command in nuru; it should probably match Jaribu's
  parameters; not all repos have Jaribu, they may run other frameworks.
- Jaribu option names: timewarp-jaribu
  `source/timewarp-jaribu-testing-platform/jaribu-command-line-options.cs` and the readme's
  filter table.
- The brief that names `./bin/dev test <files>` lives in timewarp-ganda (implement oracle prompt).
