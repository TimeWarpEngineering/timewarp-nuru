# RR-devcli-03 by grok-4.7 (reviewer-grok)

RR-devcli-03 Revise
`FixAsync` passes the `gh` token as `--password` and, off Windows, adds `--store-password-in-clear-text` (`dev-doctor-nuget-checks.cs:217-228`). The Design at `:16-21` names that command and the clear-text store. On this machine `gh auth status` reports the token in the keyring, with scope `admin:org`. `timewarp-state`'s `nuget.config` has no `<clear />` and does not list the feed, and `~/.nuget/NuGet/NuGet.Config` has no `TimeWarpEngineering` source, so the missing-source result is `DevDoctorFix.Local` (`:175-181`) and `--fix` would write the token. That makes the Design's reason "the same token gh already keeps on disk" false here. The raiser's restore check (feed `NotFound`, `Humanizer.Core` and `TimeWarp.Nuru` restored) was not re-run. A false reason does not make the specified write a broken check.
Corrected claim: Not a Violation. The clear-text write is the mechanism the Design specifies. Stopping it is a decision to change that Design. The keyring storage and the unreproduced "every restore fails with 401" sentence are facts about the Design's reasons, not a defect in the write.


Status: complete
