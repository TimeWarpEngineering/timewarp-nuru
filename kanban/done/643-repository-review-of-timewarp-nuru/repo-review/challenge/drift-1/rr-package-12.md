# RR-package-12 by grok-4.7 (reviewer-grok)

RR-package-12 Revise
The re-verify's facts hold, and the DevCli half is a broken package contract rather than an evidence gap. Independence is a different model from the re-verifier. Round 1 upheld the gap title before `ci-run-lookup.cs` existed.

`source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:15` still sets `SuppressDependenciesWhenPacking`, and the project has no `PackageReference`. The published 4.0.0-beta.31 nuspec has no dependency group. `build/TimeWarp.Nuru.DevCli.props:21-25` compiles every `content/any/services/*.cs` into the consumer. `ci-run-lookup.cs` calls `Gh.Run().List().WithWorkflow().WithCommit().WithStatus().WithNoValidation().ListRunsAsync()` and reads `GhWorkflowRun.DatabaseId`, `Event`, `HeadSha`, and `CreatedAt`. That API is in the TimeWarp.Amuru.Tools 3.0.0-beta.9 commit `461c9d5b` (`GhCommandBuilder` implements `ICommandBuilder`, which already had `WithNoValidation` in Amuru 3.0.0-beta.2) and in the 3.0.0-beta.10 package. The 3.0.0-beta.2 Tools XML has no `Gh` type. The readme at `source/timewarp-nuru-devcli/readme.md:431` names 3.0.0-beta.9, so this file matches that stated minimum. That readme is not the packed one.

Roslynk's tools pin is real and live: `Directory.Packages.props:13` and `:16` are 3.0.0-beta.2 and DevCli 4.0.0-beta.12, and `tools/dev-cli/Directory.Build.props:55-57` references both. `tools/dev-cli/global-usings.cs:20` imports `TimeWarp.Amuru`. Published DevCli 4.0.0-beta.31 does not yet contain `ci-run-lookup.cs`. A later DevCli release that adds it, taken alone, restores with nothing to report and fails in that file. Repos already on Tools 3.0.0-beta.9 or newer do not hit this file. That does not clear the skew.

`source/timewarp-nuru/timewarp-nuru.csproj:31-67` is unchanged as a reference group, and nothing enforceable says which of those packages every app should get. The comments there are not that rule. `Shell.Builder` in this package is still only the REPL clipboard. "Fix: as written" keeps a comment as the Nuru remedy and does not say to clear the suppress flag, so a new `PackageReference` would still be omitted from the nuspec.

Corrected claim: Violation. DevCli ships source every consumer compiles and declares none of the packages that source needs. Trigger (produced): Roslynk tools on Amuru.Tools 3.0.0-beta.2 and DevCli 4.0.0-beta.12 upgrades DevCli alone to a build that contains `ci-run-lookup.cs`. Impact: restore stays silent and the build fails in a file the consumer does not own. Fix: remove `SuppressDependenciesWhenPacking` and declare the minimum references, including Amuru and Amuru.Tools 3.0.0-beta.9, so they land in the nuspec. Recurrence: build `devcli-consumer-check` from the packed nupkg. The Nuru half stays an evidence gap. Put the reason for each group in a Design region, or set `PrivateAssets` on groups that are not part of the contract. A comment does not close it.

ORACLE_RESULT: Done

Status: complete
