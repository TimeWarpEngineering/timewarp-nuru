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

## Checklist

- [ ] Shared `test` command in `source/timewarp-nuru-devcli` with file arguments and the five selection options
- [ ] Runner seam so a repo supplies how a file and the full suite run
- [ ] Jaribu runner shipped in the package
- [ ] An unsupported option fails loudly
- [ ] timewarp-nuru `tools/dev-cli` uses the shared command; `--phase` and `--coverage` still work
- [ ] Tests for argument and option parsing, serial order, and the exit code on a failing file
- [ ] Package docs describe the command and how a repo plugs in its runner
- [ ] `cd tests/devcli-consumer-check && dotnet build` is clean before pushing (it compiles the DevCli content without the repo `.editorconfig`, so TWA0023 type-stem naming and other rules the repo silences are errors there; this broke 611's first CI run). Do not suppress rules in the content.
- [ ] Follow-up task filed in timewarp-jaribu to adopt the new package version

## Session

- Created: d53b34e6-230e-40f9-ad36-4e7e0ca84aca (2026-12-07)

## Notes

- Source: walk retro of timewarp-jaribu task 083, PR
  https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/78
- Steven 2026-12-07: file the shared command in nuru; it should probably match Jaribu's
  parameters; not all repos have Jaribu, they may run other frameworks.
- Jaribu option names: timewarp-jaribu
  `source/timewarp-jaribu-testing-platform/jaribu-command-line-options.cs` and the readme's
  filter table.
- The brief that names `./bin/dev test <files>` lives in timewarp-ganda (implement oracle prompt).
