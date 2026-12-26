# RR-package-03 by grok-4.7 (reviewer-grok)

RR-package-03 Uphold
The DevCli project still packs the repository root readme. `source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:36` includes `$(RepositoryRoot)readme.md` at the package root, and `source/Directory.Build.props:23` sets `PackageReadmeFile` to `readme.md`. `msbuild/repository.props:5` sets `RepositoryRoot` to the repository root. The root readme's first heading is "TimeWarp.Nuru". `source/timewarp-nuru-devcli/readme.md` is headed "TimeWarp.Nuru.DevCli" and is not a packed item. The local `artifacts/packages/TimeWarp.Nuru.DevCli.4.0.0-beta.27.nupkg` contains that root readme. `SuppressDependenciesWhenPacking` is still true at `:15`, so the unpacked project readme is where the dependency list, the opt-in build snippet (`readme.md:68-84`), and the links to `dev-audit.md`, `dev-test.md`, and `migration-notes.md` live. Those markdown files are not in the pack globs. Daemon, MCP host, and search pack a project-local `readme.md`. The consumer-check file no longer says the project readme is in the package. The pack item is sufficient. The remedy holds: pack `source/timewarp-nuru-devcli/readme.md` and make links to files that stay unpacked absolute.


Status: complete
