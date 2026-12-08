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

## Checklist

- [ ] Add group entries with descriptions to `CapabilitiesResponse`, for example a `Groups` list of
      `{ Path, Description }`. Keep it additive, so older readers ignore it.
- [ ] Emit them in `capabilities-emitter.cs` (near the `GroupPath` handling, ~153).
- [ ] Use the group description in generated help: in `help-emitter.cs` `EmitCommands` (~116-197),
      show it under the group heading when one is set.
- [ ] Tests: the capabilities JSON includes the group description, and help shows it.
- [ ] Version bump for a release.

## Notes

- Raised by Steve 2026-12-08 while reviewing `ganda --help`.
- Pairs with task 616 (help first column must not shrink). They can ship in the same Nuru release.

## Session

- Created: 46559ffb-7b1c-4d51-b5fc-44d761dced88 (2026-12-08)
