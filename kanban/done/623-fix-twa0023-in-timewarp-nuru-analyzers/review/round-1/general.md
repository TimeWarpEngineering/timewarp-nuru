# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/623-fix-twa0023-in-timewarp-nuru-analyzers` vs merge-base `f1ec89e2` (product commit `aae446a1`), checked against the original task and `## Goal (implementer restatement)`

## Summary

The product diff renames identifiers in `source/timewarp-nuru-analyzers` so they end with the type stem, and updates 13 member uses in `source/timewarp-nuru-build/GenerateNuruJsonContextTask.Extraction.cs`. Parsing sources are untouched. `.editorconfig` still has `dotnet_diagnostic.TWA0023.severity = none`. No `#pragma`, `SuppressMessage`, `<NoWarn>`, or `[TypeStemIdentifier]` was added. Diagnostic id strings such as `NURU_S001` are unchanged.

Every changed `.cs` file has the same line count as before. Comparing tokens line by line, the only differences are identifiers, including identifiers inside interpolation holes. String text outside those holes, keywords, numbers, and punctuation are unchanged. The two hand-chosen names in Results (`readyServiceDefinition`, `handledRequestNamedTypeSymbol`) replace the previous locals of the same symbols.

The implementer restatement matches the original task: analyzers folder only, parsing left for task 624, opt-out left for task 625, no suppression, generated output checked, outside callers updated rather than renamed for their own TWA0023. No misread.

`## Results` and `### How to validate` cover the rename: `./bin/dev build`, the analyzers project with the rule at warning (0 TWA0023 under that folder), a generated-output diff with the `alias_skip` hash called out, and the 43 generator test files that reference the analyzer project. Those gates were not re-run.

Design regions in the edited model files still name the members from before the rename.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-nuru-analyzers/generators/models/handler-definition.cs:18
- Description: The rename updates member names and leaves `#region Design` naming the old members. A Design region that still names removed members is part of this change. The behavior sentences are still right; the backtick names are the previous identifiers. Confirmed by comparing each backtick with the member on `master` and on this branch. The stale names and the members that replaced them:
  - `handler-definition.cs`: `SuccessValueKind` → `SuccessResultValueKind`, `RenderedValueKind` → `RenderedResultValueKind`, `HandlerReturnType.ValueKind` → `ResultValueKind`
  - `app-model.cs`: `ExplicitEndpointTypes` → `ExplicitEndpointTypesEquatableArray`, `DiscoverEndpointsLocation` → `DiscoverEndpointsLocationInfo`, `ExtensionMethods` → `ExtensionMethodsEquatableArray`, `BuildSite` → `BuildInterceptSite`, `McpRoute` → `McpRouteModel`, `ServeRoute` → `ServeRouteModel`, `InterceptSitesByMethod` → `InterceptSitesByMethodEquatableArray`
  - `route-definition.cs`: `Implements` → `ImplementsEquatableArray`, `GroupPath` → `GroupPathEquatableArray`, `GroupDescriptions` → `GroupDescriptionsEquatableArray`
  - `service-definition.cs`: `ConstructorDependencyTypes` → `ConstructorDependencyTypesEquatableArray`, `ConstructorParameters` → `ConstructorParametersEquatableArray`, `RegistrationLocation` → `RegistrationLocationInfo`
  - `service-resolver-emitter.cs`: the same `ConstructorParameters` and `ConstructorDependencyTypes` names
  - `generator-model.cs`: `Endpoints` → `EndpointsEquatableArray`, `HelpOptions` → `OptionsHelpModel`, `ReplOptions` → `OptionsReplModel`
  - `delegate-signature.cs`: `TaskResultType` → `TaskResultDelegateTypeInfo`
  - `enum-info.cs`: `MemberNames` → `MemberNamesEquatableArray`
  - `help-model.cs`: `ExcludePatterns` → `ExcludePatternsEquatableArray`
  - `repl-model.cs`: `Default` → `DefaultReplModel`
  - `service-extraction-result.cs`: `Location` → `LocationInfo`
- Suggestion: Update those Design backticks to the current member names. Leave the sentences that describe why the member exists.
- Status: open
