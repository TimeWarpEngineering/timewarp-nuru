# Stop publishing the Analyzers package, and drop its logging library

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-package-07:** The separate Analyzers package has no user, and breaks an app that adds it.
- [x] **RR-package-09:** The analyzer still ships and excuses a logging library it no longer uses.

## What to do

- Set `IsPackable` to false. `TimeWarp.Nuru` already carries the DLL. Unlisting the published versions is a separate manual step.
- Delete the packed logging DLL, its references and the warning exceptions. Make CS8785 an error in tests. Give the comment in
  `nupkg-layout-check.cs` another example.

## Findings

### RR-package-07

- **Where:** `source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj:25-29`, `:66-81`; `nuru.csproj:113-124`
- **Fix:** set `IsPackable` to false and delete the packing items. `nuru.csproj` packs the DLL by path and does not need them.
  Unlist the published versions. The example in `source/timewarp-nuru-devcli/readme.md:91` names the package.

### RR-package-09

- **Where:** `nuru.csproj:8-10`, `:46-49`, `:119-120`; `source/Directory.Build.props:8-12`;
`source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj:37-42`, `:68-69`; `tests/Directory.Build.props:15-17`;
`tests/test-apps/Directory.Build.props:4-6`
- **Fix:** delete the packed file, `AnalyzerDependencyTfm`, the two package references with their NU1510 exceptions, the layout
  entry, and the three suppressions.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T54 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The scope expansion is approved: take the package update in this card, because no other card of this repository has done it and the audit requires it once the pin file changes. That is TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.19, TimeWarp.SourceGenerators 1.0.0-beta.24 and TimeWarp.Terminal 2.0.0-beta.11. Put it in a commit of its own, before this card's change.
What the releases change:
- Amuru beta.19: `DotNetRunBuilder` has no `WithFile` and no `WithProject` any more, run ids of the gh commands are `long`, the `Download` signature changed, and `dotnet tool run` gets its own `--`, so callers must not pass one.
- SourceGenerators beta.24: the `excluded_files` option of TW0001 and TW0007 is deleted. Use a section for the same files with `severity = none`.
The same update is already merged in the sibling repositories, so copy their solution: timewarp-ganda pull request 983, and the current master of timewarp-jaribu and timewarp-muundo (tools/dev-cli and .editorconfig).
Important here: this repository also SHIPS code that calls Amuru, in `source/timewarp-nuru-devcli/content/` (for example `test-runners/jaribu-dev-test-runner.cs` calls `WithFile`). It compiles in every consumer, so it must work with Amuru beta.19 too, and the package must require at least that version. Look for the old calls in all of `source/`, `tools/`, `tests/`, `runfiles/` and `samples/`.
Merge origin/master first. Run the build, `dev self-install`, the tests and the audit, remove the `## Blocked` section, commit, and go on.
```

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The review approved this card. It stopped only because the pull request conflicted with master. origin/master is now merged into the branch. If more cards merged since, merge origin/master again, keep both sides' intent, and look for new callers of the old Amuru API (`WithFile`, `WithProject`, string run ids) that came in with them. Then let CI pass and merge.
```
