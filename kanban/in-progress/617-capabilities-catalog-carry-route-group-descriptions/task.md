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
`documentation/user/features/agent-invocation.md` now describes the `groups` array. Fluent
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

### How to validate

Smoke: `ganda runfile cache --clear`, then
`dotnet run --file tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs`.

Expect: 6/6 pass. These tests check that:
- `--capabilities` has `"groups"` with `{ "path": ["t617board"], "description": "Manage the t617 board" }`
  and `{ "path": ["t617board", "column"], "description": "Work with board columns" }`;
- there is no `"groups"` member when no group has a description;
- `FilterByGroup("t617board column")` keeps only the nested group;
- `--help` prints each description under its group heading;
- `t617board column --help` prints the description under `t617board column commands:`;
- a `DiscoverEndpoints(typeof(T617BoardGroup))` edition reports the group as `["column"]`.

In a real CLI, give a `[NuruRouteGroup("kanban", Description = "Manage kanban tasks")]` base class one
route that sits directly in the group. `app --help` then shows `kanban:` followed by
`  Manage kanban tasks`, and `app --capabilities` lists it under `groups`.

## Notes

- Raised by Steve 2026-12-08 while reviewing `ganda --help`.
- Pairs with task 616 (help first column must not shrink). They can ship in the same Nuru release.

## Session

- Created: 46559ffb-7b1c-4d51-b5fc-44d761dced88 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2593a3c7-272e-4368-89e0-47f2bbbfd97d, max-turns 500, Done — 2026-12-08T15:36:49Z
