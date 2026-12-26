# RR-package-08 by grok-4.7 (reviewer-grok)

RR-package-08 Revise
`timewarp-nuru.csproj:156-163` packs eight third-party DLLs into `build/net11.0`, and `nupkg-layout-check.cs:56-63` requires the same eight. The task source names `Microsoft.Build.Framework`, `Microsoft.Build.Utilities`, and `Microsoft.CodeAnalysis` (`global-usings.cs:5-7`, `GenerateNuruJsonContextTask.cs:29`). It does not name `StringTools`, `ConfigurationManager`, `EventLog`, or `ProtectedData`. On the published `TimeWarp.Nuru` 4.0.0-beta.31 package those eight install to 12,247,912 bytes (the six support files 2,038,552; the two Roslyn files 10,209,360) and compress to 4,433,431 bytes of an 8,917,077-byte package. The same uncompressed sizes are in `source/timewarp-nuru-build/bin/Debug/net11.0`. The 12 MB installed-size claim holds. The claims that the six can be removed and that the SDK Roslyn copies take about 0.4 s less were measured once by the boundary reviewer and were not run again here, so both stay hypotheses.
Corrected claim: Opportunity. The JSON task ships those eight DLLs, 12.2 MB installed and about half of the 4.0.0-beta.31 download. Whether the task still runs without the six, and whether the SDK Roslyn copies are faster, is unverified here. Fix: stop packing the six first, then try loading Roslyn from the SDK, and shorten `NuruRequiredPackageEntries` to match.


Status: complete
