# Work: 639 Refresh outdated NuGet packages

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru (filter TimeWarp*).
- TimeWarp.Builder 2.1.0-beta.2 -> 2.1.0-beta.3
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only)
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only)
- TimeWarp.Contracts 2.0.0-beta.38 -> 2.0.0-beta.40
- TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13
- TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never name an id whose fix deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 4.0.0-beta.27 to 4.0.0-beta.28 (-beta.N suffix).
