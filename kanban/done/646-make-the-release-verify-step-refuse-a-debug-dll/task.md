# Make the release verify step refuse a Debug DLL

## Description

The Amuru packages shipped Debug builds for months, and the release check compared file names only.

## Depends on

- TimeWarpEngineering/timewarp-amuru#174

## Checklist

- [x] In the verify step of `TimeWarp.Nuru.DevCli`, open every packed DLL, analyzers included, and refuse one that was built in Debug. Name the package and the DLL in the error.
- [x] Test with a Release package and a Debug one.
- [x] List our repositories whose current packages would be refused in `work.md`.

## Constraints

- A repository that takes this check needs Release packages first, or its next release is refused.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven approved filing this on 2026-12-26. It is recommendation T33 of the repository review in TimeWarpEngineering/timewarp-amuru#173. Before changing anything, read `repo-review/decisions.md` there, the note on T33 in `repo-review/recommendations.md`, and RR-build-01 in `repo-review/disposition.md` and `repo-review/boundaries/`. Where they differ, decisions come first, then the disposition. The review looked at snapshot 5fd887f, so check that each place still looks the same.
