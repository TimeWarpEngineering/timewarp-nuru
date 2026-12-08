# Capabilities catalog: carry route-group descriptions

## Description

`[NuruRouteGroup(prefix)] { Description = "…" }` (`source/timewarp-nuru/attributes/nuru-route-group-attribute.cs:29-45`)
is parsed by the generator (`endpoint-extractor.groups.cs:238,263`), but nothing uses it:
not the help emitter and not the capabilities emitter. The capabilities schema
(`source/timewarp-nuru/capabilities/capabilities-response.cs`) has only
`EndpointCapability.GroupPath` (~118) and a per-endpoint `Description` (~120).

So a consumer that reads `--capabilities` cannot show a real group description. The ganda launcher
(timewarp-ganda task 813) merges sibling catalogs to build its root help. Today it shows each group
with one of its subcommands' descriptions (for example, `kanban → Move a task to the archived column`).

## Goal (implementer restatement)

`[NuruRouteGroup("x", Description = "…")]` sets a group description that the generator never reads
(the extractor only reads the prefix; the `Description` the card cites at lines 238/263 is
`[GroupOption]`'s). Make the description flow end to end:

- The generator reads `NuruRouteGroupAttribute.Description` for every group class in a request's
  base-class chain and keeps it on the route model, keyed by the group's full prefix
  (`admin`, `admin config`).
- `CapabilitiesResponse` gains an additive, nullable `Groups` list of `GroupCapability { Path, Description }`
  (`Path` uses the same segments as `EndpointCapability.GroupPath`). It is omitted from JSON when no
  group has a description, so older readers and older documents are unaffected. `FilterByGroup` keeps
  only groups under the filter.
- Root help (`--help`) prints the description under a group's heading, and group help
  (`<group> --help`) prints it under the `<group> commands:` header, when one is set.
- Acceptance: a test shows the `--capabilities` JSON carries the group path and description
  (nested groups too, and none when unset), and a test shows root help and group help print it.
- Version bump so this ships in the next Nuru release.

## Checklist

- [x] Add group entries with descriptions to `CapabilitiesResponse`, for example a `Groups` list of
      `{ Path, Description }`. Keep it additive, so older readers ignore it.
- [x] Emit them in `capabilities-emitter.cs` (near the `GroupPath` handling, ~153).
- [x] Use the group description in generated help: in `help-emitter.cs` `EmitCommands` (~116-197),
      show it under the group heading when one is set.
- [x] Tests: the capabilities JSON includes the group description, and help shows it.
- [x] Version bump for a release. (`source/Directory.Build.props` is already 4.0.0-beta.22 from task 616,
      and beta.22 is not tagged yet, so this ships in that release with no further bump.)

## Results

`[NuruRouteGroup(prefix, Description = "…")]` now reaches `--capabilities` and help. The card said the
generator already parsed it, but it did not: the `Description` at `endpoint-extractor.groups.cs:238,263`
belongs to `[GroupOption]`. The extractor now reads each group class's description while it walks the
base-class chain and stores it on `RouteDefinition.GroupDescriptions`, keyed by the group's full prefix
(`admin`, `admin config`). `CapabilitiesResponse` has a new nullable `Groups` list of
`GroupCapability { Path, Description }`. `Path` uses the same segments as `EndpointCapability.GroupPath`.
`Groups` is the last member and is omitted from JSON when no group has a description, so older readers
and older documents still work. `FilterByGroup` keeps only the groups under the filter. Root `--help`
prints the description under the group heading, and `<group> --help` prints it under the
`<group> commands:` header. A filtered edition (`DiscoverEndpoints(typeof(Group))`) strips parent
prefixes, and the description keys drop the same words (`RouteDefinition.WithStrippedGroupPrefix`), so
`column` still finds its description after `t617board` is stripped. The groups emission is a new
`CapabilitiesGroupsEmitter`, because `capabilities-emitter.cs` would exceed the 500-line limit (TWA0038).
`documentation/user/features/agent-invocation.md` now describes the `groups` array. `changelog.md` `## [Unreleased]` has an `### Added` **Capabilities** entry for it. Fluent
`WithGroupPrefix(...)` groups have no description API, so they are unchanged. In root help, a group shows
its description only when it has its own heading, meaning at least one route sits directly in that group.
Side fix: `capabilities-08-runtime-catalog.cs` did not compile standalone on master (IDE1006 on a local
`const legacyJson`), so it is renamed to `LegacyJson`.

Gates:

- `./bin/dev build`: passed (0 warnings, 0 errors).
- `./bin/dev test <file>` is not available here ("Unknown command"), so each test file ran on its own,
  one after another, with `dotnet run --file <file>`:
  - `tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs` (new): 6/6 passed
  - `tests/timewarp-nuru-tests/capabilities/capabilities-08-runtime-catalog.cs` (edited): 12/12 passed
  - covering `tests/timewarp-nuru-tests/capabilities/capabilities-01-basic.cs`: 10/10 passed
  - covering `tests/timewarp-nuru-tests/capabilities/capabilities-03-groups.cs`: 7/7 passed
  - covering `tests/timewarp-nuru-tests/capabilities/capabilities-04-roundtrip.cs`: 8/8 passed
  - covering `tests/timewarp-nuru-tests/capabilities/capabilities-group-filter.cs`: 10/10 passed
  - covering `tests/timewarp-nuru-tests/generator/generator-19-group-filtering.cs`: 7/7 passed
  - covering `tests/timewarp-nuru-tests/help/help-02-table-formatting.cs`: 13/13 passed
  - covering `tests/timewarp-nuru-tests/help/help-04-group-level-help.cs`: 6/6 passed
  - covering `tests/timewarp-nuru-tests/help/help-07-description-special-chars.cs`: 3/3 passed
  - covering `tests/timewarp-nuru-tests/help/help-10-configure-help-filtering.cs`: 7/7 passed
  - covering `tests/timewarp-nuru-tests/routing/routing-29-multiword-group-alias.cs`: 3/3 passed
  - covering `tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-groups.cs`: 10/10 passed
- `./bin/dev deps check`: not run, because no package reference changed.

Fix pass for review round 1 (M1, M2, M3):

- M1: `changelog.md` `## [Unreleased]` `### Added` gains a **Capabilities** entry for `groups`,
  `CapabilitiesResponse.Groups`, `GroupCapability`, `FilterByGroup`, and the help lines (617).
- M2: `Should_roundtrip_groups_and_tolerate_their_absence` deserializes the `--capabilities` output
  through `CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse` and checks both groups, then
  loads a document with no `groups` member and checks `Groups` is null.
- M3: `capabilities-10-group-descriptions.cs` is now mode `100755`, like its siblings.
- `./bin/dev build`: passed (0 errors).
- `dotnet run --file tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs`: 7/7 passed

### How to validate

Smoke: `ganda runfile cache --clear`, then
`dotnet run --file tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs`.

Expect: 7/7 pass. These tests check that:
- `--capabilities` has `"groups"` with `{ "path": ["t617board"], "description": "Manage the t617 board" }`
  and `{ "path": ["t617board", "column"], "description": "Work with board columns" }`;
- that output deserializes through `CapabilitiesJsonSerializerContext` with both groups, and a document
  with no `groups` member loads with `Groups` null;
- there is no `"groups"` member when no group has a description;
- `FilterByGroup("t617board column")` keeps only the nested group;
- `--help` prints each description under its group heading;
- `t617board column --help` prints the description under `t617board column commands:`;
- a `DiscoverEndpoints(typeof(T617BoardGroup))` edition reports the group as `["column"]`.

In a real CLI, give a `[NuruRouteGroup("kanban", Description = "Manage kanban tasks")]` base class one
route that sits directly in the group. `app --help` then shows `kanban:` followed by
`  Manage kanban tasks`, and `app --capabilities` lists it under `groups`.

### Review

- Round 1 (2026-12-08): effort 2, roster `general`. No bug found. Counts: bug 0, suggestion 2 open,
  nit 1 open.
  - M1 (suggestion, open): `changelog.md` `## [Unreleased]` has no entry for `groups` / `GroupCapability`
    and the help change.
  - M2 (suggestion, open): no test deserializes a `groups` document into `CapabilitiesResponse`.
  - M3 (nit, open): the new test file is mode `100644`; its siblings are `100755`.
- Round 2 (2026-12-08): effort 2, roster `general`, scope the fix delta (`be7c4b36`). M1, M2, and M3 are
  fixed. No new finding. Final counts: bug 0; suggestion 0 open, 2 fixed, 0 wontfix; nit 0 open, 1 fixed,
  0 wontfix.
- Disposition: `clean`, 2 rounds, 0 open, no `wontfix`, no escalation.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- Raised by Steve 2026-12-08 while reviewing `ganda --help`.
- Pairs with task 616 (help first column must not shrink). They can ship in the same Nuru release.

## Session

- Created: 46559ffb-7b1c-4d51-b5fc-44d761dced88 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2593a3c7-272e-4368-89e0-47f2bbbfd97d, max-turns 500, Done — 2026-12-08T15:36:49Z
- Review oracle, round 1: reviewer `general` (claude, vendor anthropic, model claude-fable-5-2), session d723d7aa-70db-431c-8123-e783653d45b8, effort 2, max-turns 120, Blocked (fix pass needed for open findings M1 M2 M3) — 2026-12-08T15:40:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-fable-5-2, response model claude-fable-5-2), session d723d7aa-70db-431c-8123-e783653d45b8, max-turns 120, artifacts general.md, merged.md — 2026-12-08T15:41:22Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d5542df0-c61a-4924-a9c5-240ed75bda3e, max-turns 500, Done — 2026-12-08T15:43:51Z
- Review oracle, round 2: reviewer `general` (claude, vendor anthropic, model claude-fable-5-2), session 2520b4b6-af52-456f-a6ce-14968c9d6d7b, effort 2, max-turns 120, Done (disposition clean, 0 open) — 2026-12-08T15:45:07Z
