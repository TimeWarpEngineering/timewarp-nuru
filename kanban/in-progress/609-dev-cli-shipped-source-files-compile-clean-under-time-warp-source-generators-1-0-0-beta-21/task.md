# DevCli shipped source files compile clean under TimeWarp.SourceGenerators 1.0.0-beta.21

## Description

`TimeWarp.Nuru.DevCli` ships C# source files under `content/any/`. A consuming repo
compiles them with its own analyzers. With `TimeWarp.SourceGenerators` at
`1.0.0-beta.21`, DevCli `4.0.0-beta.19` does not compile in a consumer.

Seen on timewarp-ganda task 787 (2026-12-04), which tried to move ganda's
`TimeWarp.SourceGenerators` pin from `1.0.0-beta.18` to the newest version. The walk
stopped Blocked at implement:

- 41 DevCli files under `content/any/` raise 244 TWA0023 errors (type-stem
  identifiers) and 58 TW0007 errors (file-level usings).
- Examples: `endpoints/release-command.guards.cs`,
  `services/nuget-version-service.cs`, `endpoints/audit-command.cs`.

The consumer cannot fix files a package ships, so ganda holds its pin at
`1.0.0-beta.18` (`package-pin-currency.hold` in its `.editorconfig`, citing task 787)
until a DevCli release compiles clean.

This repo pins `TimeWarp.SourceGenerators` at `1.0.0-beta.17`
(`Directory.Packages.props`), so its own build does not see these errors.

Outcome: a published `TimeWarp.Nuru.DevCli` release, after `4.0.0-beta.19`, whose
shipped source files compile with no TWA0023 and no TW0007 error under
`TimeWarp.SourceGenerators` `1.0.0-beta.21` or the newest version at the time.

## Requirements

- Move this repo's `TimeWarp.SourceGenerators` pin to the newest published version
  (`1.0.0-beta.21` or later) so the errors show here.
- Fix the diagnostics in the DevCli sources. Do not suppress them: no `#pragma`,
  `<NoWarn>`, or `.editorconfig` downgrade. Other analyzer ids the new version raises
  in this repo (ganda also saw TWA0053 and TWA0054 in its own code) are fixed the
  same way.
- The shipped `content/any/` files are the ones that must be clean. Check the packed
  files, not only the project that builds them.
- Publishing the DevCli release waits for Steven's explicit go-ahead. The walk stops
  at the merged fix and cuts no release.

## Checklist

- [ ] Pin moved to the newest `TimeWarp.SourceGenerators`
- [ ] Reproduce the TWA0023 and TW0007 errors in the DevCli sources
- [ ] DevCli sources fixed with no suppression
- [ ] Rest of the repo builds under the new pin
- [ ] A consumer build of the packed DevCli content shows no TWA0023 or TW0007
      (a local pack restored into a scratch consumer is enough)
- [ ] `./bin/dev build`, the touched tests, and `ganda repo audit` pass

## Session

- Created: 95ce3a9f-d888-48b9-a1bb-852cef4f4e01 (2026-12-04)

## Notes

- Blocks TimeWarpEngineering/timewarp-ganda task 787 (adopt the newest
  `TimeWarp.SourceGenerators`). After the DevCli release, 787 re-walks.
- The error counts come from the 787 walk's Blocked report, not from a run in this
  repo. The first checklist step reproduces them here.
- why: Steven 2026-12-04 launched ganda 787; its walk reported the fix belongs here.
