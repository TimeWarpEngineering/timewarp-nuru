# Run the JSON context task only when needed, on the same code as the generator

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-package-01:** The JSON context task runs on every build and makes the compiler run again.
- [ ] **RR-package-06:** Constructed: the JSON task and the generator do not look at the same code.

## What to do

- Write the file only when it differs, and give the target inputs and outputs.
- Find apps through the generator's own search. Pass the project constants and language version. Let unexpected errors fail the build.
- **Done when** a second build of a sample skips the compiler, and a route result with no JSON registration gives a diagnostic.

## Findings

### RR-package-01

- **Where:** `source/timewarp-nuru-build/build/TimeWarp.Nuru.Build.targets:25-40`;
`source/timewarp-nuru-build/GenerateNuruJsonContextTask.cs:149`
- **Fix:** write the file only when its content differs. Give the target `Inputs` (sources, references, project files) and an
  `Outputs` stamp file, and add the `Compile` item in a separate target that always runs. Add the file to `FileWrites`.

### RR-package-06

- **Where:** `source/timewarp-nuru-build/GenerateNuruJsonContextTask.cs:76`, `:109-113`;
`source/timewarp-nuru-build/GenerateNuruJsonContextTask.Extraction.cs:60-90`
- **Fix:** let the task find apps through the same `Build()` search as the generator. Pass `DefineConstants` and `LangVersion` to it.
  Let unexpected exceptions fail the build, which answers Q1.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T16 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
