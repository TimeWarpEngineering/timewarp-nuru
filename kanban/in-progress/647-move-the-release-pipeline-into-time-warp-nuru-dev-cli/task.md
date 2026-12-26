# Move the release pipeline into TimeWarp.Nuru.DevCli

## Description

Nine of our repositories hold their own copy of the release pipeline. A fix in one does not reach the others: Nuru fixed the Debug packages, and Amuru's copy kept shipping them.

## Depends on

- 646

## Checklist

- [x] Compare the bodies of the copies first. The review compared only the method names. Record what really differs.
- [x] Move the release mode into DevCli as one tested service. A repository supplies only what differs, such as the feed and the site to notify.
- [ ] Use it in this repository, and prove it with `dev release --dry-run`.
- [x] If the pipeline reads the CI run list, use `ListRunsAsync` from `TimeWarp.Amuru.Tools`, or say in `work.md` why not. Amuru deletes that method when nothing calls it.

## Constraints

- Do not change the other repositories here, and do not cut a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven approved filing this on 2026-12-26. It is recommendation T34 of the repository review in TimeWarpEngineering/timewarp-amuru#173. Before changing anything, read `repo-review/decisions.md` there, the note on T34 in `repo-review/recommendations.md`, and RR-build-06 in `repo-review/disposition.md` and `repo-review/boundaries/`. Where they differ, decisions come first, then the disposition. The review looked at snapshot 5fd887f, so check that each place still looks the same.
