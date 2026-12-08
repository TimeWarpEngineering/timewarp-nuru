# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** branch `task/617-capabilities-catalog-carry-route-group` vs its merge base with `master`
(commit `6dcc4a14`): 16 product files under `source/`, `tests/`, `documentation/`.

## Summary

The change reads `[NuruRouteGroup(Description = ...)]` in the extractor, keeps it on `RouteDefinition`
keyed by the group's full prefix, emits a nullable `CapabilitiesResponse.Groups` list, and prints the
description in root help and group help. The code is correct on every path read: the catalog paths match
`EndpointCapability.GroupPath`, an `[Operation(Group)]` endpoint drops the route-group descriptions with
its prefix, a filtered edition re-keys descriptions by the stripped prefix, and the JSON member is
omitted when null. No bug was found. Three small gaps are open: no changelog entry, no typed
round-trip test for the new member, and a missing executable bit on the new test file.

## What was checked

- **Card premise.** The card says the generator already parsed the group description at
  `endpoint-extractor.groups.cs:238,263`. At the merge base those lines read `[GroupOption]`'s
  `Description`. The implementer's correction is right, and the restatement matches the card's checklist.
  No misread.
- **Extractor.** `ExtractGroupInfo` reads `Description` from the same attribute that supplies the prefix,
  per class in the base chain. `BuildGroupDescriptions` joins the non-empty prefixes with a space, the
  same way `FullPrefix` is built, so a description key equals `RouteDefinition.GroupPrefix` for a route
  directly in that group.
- **Operation groups.** `WithoutRoutePrefix` clears `GroupDescriptions` with the prefix
  (`operation-endpoint-extractor.cs:129`), and it runs before the route is built
  (`endpoint-extractor.cs:163-165`). `ApplyCliBindingGroup` only applies when there is no route-group
  prefix, so no description exists there.
- **Catalog paths.** `CapabilitiesGroupsEmitter` splits the prefix on spaces.
  `RouteDefinition.CatalogGroupPath` does the same for `GroupPath`, so `groups[].path` and
  `endpoints[].groupPath` use the same segments.
- **Filtered editions.** Both copies of `StripGroupPrefixAboveMatchedType` now call
  `WithStrippedGroupPrefix`. It drops the same number of leading words from each description key as from
  the prefix, drops a group whose key is fully removed, and is a no-op on a second call. No other site
  assigns `GroupPrefix` on an existing route.
- **Default array.** `GroupDescriptions` defaults to a default `EquatableArray`. Every reader checks
  `IsDefaultOrEmpty` first, so fluent `WithGroupPrefix(...)` routes are safe.
- **JSON contract.** `Groups` is declared last, is nullable, and the context uses `WhenWritingNull` with
  no `UnmappedMemberHandling`, so an older reader ignores `groups` and an older document loads.
  `GroupCapability` and `IReadOnlyList<GroupCapability>` are registered in the serializer context.
  `FilterByGroup` is the only place that copies a `CapabilitiesResponse`, and it carries `Groups`.
- **Help.** Root help prints the description after the cyan heading and before the table. Group help
  prints it after `<group> commands:` and before the blank line. Both are skipped when unset.
- **Limits.** `capabilities-emitter.cs` is 499 lines, which is why the groups emission is a new file.
- **Version.** `source/Directory.Build.props` is `4.0.0-beta.22`. `git ls-remote --tags origin
  'v4.0.0-beta.2*'` lists `beta.20` and `beta.21` only, so beta.22 is not released and no bump is needed.
- **Tests.** The new file uses `.Map<T>()` and one filtered `DiscoverEndpoints(typeof(T617BoardGroup))`,
  so it is safe in the multi-mode CI assembly and does not raise NURU_A003. Type names are unique
  (`T617*`). The `legacyJson` to `LegacyJson` rename in `capabilities-08` is a naming fix, not a
  weakened assertion.
- **Recorded gates.** `## Results` records `./bin/dev build` passing and 13 test files run one by one,
  including the new file, the edited file, and the capabilities, group-filtering, and help suites the
  emitter changes touch. The only existing code that sets a group `Description` is
  `samples/endpoints/14-group-options`, and no test or doc pins its help output. The record covers the
  change. The multi-mode CI run is left to CI.

## Issues

### Issue 1 — Severity: suggestion
- File: changelog.md:8
- Description: `changelog.md` `## [Unreleased]` has no entry for this change. The change adds a public
  type (`GroupCapability`), a public property (`CapabilitiesResponse.Groups`), a new `groups` member in
  the `--capabilities` document, and a new line in `--help` and `<group> --help` for any app that
  already sets a group `Description` (for example `samples/endpoints/14-group-options`). Every earlier
  additive catalog member has an entry there: `returnType` (508-002), `destructive` (508-004),
  `localOnly` (508-005), `schema`, `openWorld`, and `title` (508-015). The release notes for beta.22
  would not mention the member that timewarp-ganda task 813 reads.
- Suggestion: Add one `### Added` entry under `## [Unreleased]`, in the form of the other
  **Capabilities** entries. Say that `[NuruRouteGroup(prefix, Description = "...")]` now appears as
  `groups: [{ path, description }]` in `--capabilities` (`CapabilitiesResponse.Groups`,
  `GroupCapability`), that the member is omitted when no group has a description, that `FilterByGroup`
  keeps the groups under the filter, and that root help and group help print the description. Include
  the limit from `## Results`: root help prints it only for a group with a route directly in it. End
  with `(617)`.
- Status: open

### Issue 2 — Severity: suggestion
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:35
- Description: No test deserializes a document that has `groups` into the DTO. The new tests read the
  JSON with `JsonDocument` and read `app.Capabilities.Groups` in process. The stated consumer
  (timewarp-ganda task 813) takes the other path: it reads the printed JSON back into
  `CapabilitiesResponse` through `CapabilitiesJsonSerializerContext`. That path covers the `required`
  members of `GroupCapability` and the context registration, and nothing pins it. The earlier additive
  members each have such a test: `Should_roundtrip_invocation` and
  `Should_load_capabilities_document_that_omits_invocation` in `capabilities-04-roundtrip.cs`, and
  `Should_roundtrip_return_type_and_tolerate_its_absence` in `capabilities-08-runtime-catalog.cs`.
- Suggestion: Add one test to `capabilities-10-group-descriptions.cs`. Deserialize the `--capabilities`
  output with `CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse`, and assert `Groups` has
  the two paths and descriptions. In the same test, deserialize a document with no `groups` member and
  assert `Groups` is null. Record the new pass count in `## Results`.
- Status: open

### Issue 3 — Severity: nit
- File: tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs:1
- Description: The new test file is committed with mode `100644`. It starts with
  `#!/usr/bin/env -S dotnet --`, and the other nine files in `tests/timewarp-nuru-tests/capabilities/`
  are `100755` (`git ls-files -s`). Running it directly as `./capabilities-10-group-descriptions.cs`
  fails with permission denied. `dotnet run --file` and the CI glob are not affected.
- Suggestion: `chmod +x tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs`
  and commit the mode change.
- Status: open
