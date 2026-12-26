# RR-devcli-04 by grok-4.7 (reviewer-grok)

RR-devcli-04 Revise
Both checks are unconditional. A missing source warns (`dev-doctor-nuget-checks.cs:163-181`), and a checkout `<clear />` warns `NeedsHuman` with the text "if this checkout needs the feed" (`:163-170`). No stored credential and no token fails (`:267-275`). The Design at `:12-19` and `:27-31` requires both even when `nuget.config` lists only nuget.org. Nuru's `nuget.config` is `<clear />` plus nuget.org, so that warning is the specified result. `LookupAsync` returns before any GitHub request or credential resolve when `github-packages` is not in the feed set (`nuget-version-service.cs:283-286`). `check-version-config.cs:10-12` says a repo that does not publish there must not need a GitHub token to release. The doctor sentence "those commands fail closed without it" is false for that default. The checks do not read `PackageFeedsResolver`. This machine has a `gh` login, so the credential failure was not observed live. The branch itself does not consult the repo's feeds.
Corrected claim: Not a Violation. The warning and the credential failure are what the doctor Design specifies. The stale sentence is the one that says `check-version` and `release` fail closed without a token. Stopping the failure changes that Design. It does not repair a check that breaks its own rule.


Status: complete
