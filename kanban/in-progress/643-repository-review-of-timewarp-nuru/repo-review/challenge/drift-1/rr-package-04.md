# RR-package-04 by grok-4.7 (reviewer-grok)

RR-package-04 Uphold
`source/Directory.Build.props:36-38` sets `GeneratePackageOnBuild` only when `Configuration` is Release, with the comment that a Debug pack overwrote the Release nupkg. `timewarp-nuru-devcli.csproj:14` then sets `GeneratePackageOnBuild` to true with no condition. That project body is evaluated after `Directory.Build.props`, and neither `Directory.Build.targets` nor `source/Directory.Build.targets` sets the property again. Those are the only two assignments. `tools/dev-cli/Directory.Build.props:82` references the project, so a Debug build of the dev CLI packs it. The project removes every `.cs` from compile and sets `IncludeBuildOutput` false, so the nupkg is source and cannot carry a Debug assembly. The checkout still has `TimeWarp.Nuru.DevCli.4.0.0-beta.27.nupkg` in `artifacts/packages`. The impact the finding states matches that: the artifact slot is rewritten under a version that may already be published, and no Debug-assembly release was found. Deleting line 14 leaves the shared Release-only property in force.


Status: complete
