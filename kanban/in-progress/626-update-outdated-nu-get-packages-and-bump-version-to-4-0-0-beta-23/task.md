# Update outdated NuGet packages and bump version to 4.0.0-beta.23

## Description

`ganda nuget outdated` on master (2026-12-12) reports 21 outdated packages: 2 minor, 19 patch,
no major. Update all of them, then bump the repo version so the merge can be released as
`4.0.0-beta.23` (`v4.0.0-beta.22` is already tagged and published).

## Requirements

Update every package `ganda nuget outdated` reports. At filing time that was:

| Package | From | To | Use |
|---|---|---|---|
| Microsoft.Extensions.Configuration | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.Binder | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.CommandLine | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.EnvironmentVariables | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.Json | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Configuration.UserSecrets | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.DependencyInjection | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Extensions.Hosting | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Http | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Extensions.Logging | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Logging.Abstractions | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Logging.Console | 11.0.0 | 11.0.1 | library |
| Microsoft.Extensions.Options.ConfigurationExtensions | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Extensions.Options.DataAnnotations | 11.0.0 | 11.0.1 | dev-only |
| Microsoft.Data.Sqlite.Core | 11.0.0 | 11.0.1 | library |
| Microsoft.Build.Utilities.Core | 18.12.2 | 18.13.1 | library (minor) |
| Microsoft.CodeAnalysis.NetAnalyzers | 11.0.100 | 11.0.101 | dev-only |
| CliFx | 3.0.1 | 3.1.0 | dev-only, benchmarks (minor) |
| System.CommandLine | 3.0.0 | 3.0.1 | dev-only, benchmarks |
| TimeWarp.Jaribu | 1.0.0-beta.21 | 1.0.0-beta.22 | dev-only, tests |
| TimeWarp.Nuru (self pin) | 4.0.0-beta.21 | 4.0.0-beta.22 | dev-only |

- Run `ganda nuget outdated` again in the task worktree and update whatever it reports then;
  the table is the filing-time snapshot.
- Fix any new analyzer diagnostics the `Microsoft.CodeAnalysis.NetAnalyzers` bump raises
  (warnings are errors). Fix the code; do not suppress.
- Bump `<Version>` in `source/Directory.Build.props` from `4.0.0-beta.22` to `4.0.0-beta.23`.
- Build and the CI test suite pass (`ganda runfile cache --clear` first).
- `ganda nuget outdated` reports nothing outdated after the change, apart from the
  `TimeWarp.Nuru` self pin, which cannot name `beta.23` before it is published.

## Checklist

- [ ] Re-run `ganda nuget outdated` and update all reported packages
- [ ] Fix any new analyzer diagnostics
- [ ] Bump `<Version>` to `4.0.0-beta.23`
- [ ] Build passes
- [ ] CI tests pass
- [ ] `ganda nuget outdated` is clean

## Session

- Created: 141c48b8-c825-4986-ba0c-e757a9f27e40 (2026-12-12)

## Notes

Steven 2026-12-12: "create task to update launch and when complete release". After this
merges and master CI is green, the launcher session cuts `v4.0.0-beta.23` with `dev release`.
