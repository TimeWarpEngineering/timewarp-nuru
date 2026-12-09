# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-nuru-analyzers/generators/models/handler-definition.cs:18
- Description: Design regions in the renamed analyzer models still backtick the pre-rename member names. The code uses the new names. Affected files and the replacements: `handler-definition.cs` (`SuccessValueKind` → `SuccessResultValueKind`, `RenderedValueKind` → `RenderedResultValueKind`, `ValueKind` → `ResultValueKind`); `app-model.cs` (`ExplicitEndpointTypes` → `ExplicitEndpointTypesEquatableArray`, `DiscoverEndpointsLocation` → `DiscoverEndpointsLocationInfo`, `ExtensionMethods` → `ExtensionMethodsEquatableArray`, `BuildSite` → `BuildInterceptSite`, `McpRoute` → `McpRouteModel`, `ServeRoute` → `ServeRouteModel`, `InterceptSitesByMethod` → `InterceptSitesByMethodEquatableArray`); `route-definition.cs` (`Implements` → `ImplementsEquatableArray`, `GroupPath` → `GroupPathEquatableArray`, `GroupDescriptions` → `GroupDescriptionsEquatableArray`); `service-definition.cs` and `service-resolver-emitter.cs` (`ConstructorDependencyTypes` → `ConstructorDependencyTypesEquatableArray`, `ConstructorParameters` → `ConstructorParametersEquatableArray`, `RegistrationLocation` → `RegistrationLocationInfo`); `generator-model.cs` (`Endpoints` → `EndpointsEquatableArray`, `HelpOptions` → `OptionsHelpModel`, `ReplOptions` → `OptionsReplModel`); `delegate-signature.cs` (`TaskResultType` → `TaskResultDelegateTypeInfo`); `enum-info.cs` (`MemberNames` → `MemberNamesEquatableArray`); `help-model.cs` (`ExcludePatterns` → `ExcludePatternsEquatableArray`); `repl-model.cs` (`Default` → `DefaultReplModel`); `service-extraction-result.cs` (`Location` → `LocationInfo`).
- Suggestion: Point each backtick at the current member. Keep the surrounding rationale.
- Source: general
- Disposition notes: fixed in fix pass 2. Each backtick in the Design regions of the 12 listed files now names the current member, including `HandlerReturnType.ResultValueKind` and the second `GroupDescriptionsEquatableArray` mention in `route-definition.cs`. Rationale text kept.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

The prompt listed no screenshots under `evidence/`. None were viewed.
