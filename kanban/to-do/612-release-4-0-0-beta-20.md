# Release 4.0.0-beta.20

## Description

Cut TimeWarp.Nuru 4.0.0-beta.20 from master. timewarp-ganda task 787 waits for this
release: `TimeWarp.Nuru.DevCli` 4.0.0-beta.19 does not compile in a consumer that uses
`TimeWarp.SourceGenerators` 1.0.0-beta.21.

Ships:
- 609 the DevCli shipped source files compile clean under `TimeWarp.SourceGenerators`
  1.0.0-beta.21 (no TWA0023, TW0007 or TWA0054), and this repo's pin moves to that version
- 607 CI: the `changes`, `green-key` and `stage` jobs run on a different runner

## Walk scope

The walk does one thing: change `<Version>` to `4.0.0-beta.20` in
`source/Directory.Build.props`, and nothing else. Make no hand commits on the branch after
the bump commit. The walk does not run `dev release`; the launcher cuts the release from
master after the merge.

## Checklist

- [ ] Bump `<Version>` to 4.0.0-beta.20 in `source/Directory.Build.props`
- [ ] PR merged, master CI green
- [ ] `dev release --dry-run` then `dev release`
- [ ] release:published run green; all packages on nuget.org
- [ ] `skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.20`; summary pasted on the release

## Session

- Created: 554d38fc-a47b-4fcf-91e3-0c6eb8a20878 (2026-12-05)

## Notes

Consumer change: 609 renamed DevCli members a consuming repo can call (audit and benchmark
interface parameters, `RepoConfig` and `PackageFeedLookup` properties, the attestation mode
constants). The DevCli migration notes list them, with the global usings a consumer must
supply.

why: Steven 2026-12-05 "cut the DevCli release"
