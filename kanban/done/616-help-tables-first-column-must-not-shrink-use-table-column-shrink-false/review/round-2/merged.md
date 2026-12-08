# Round 2 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

Round 1 raised no findings, so there are no prior `M#` ids to carry.

## Issues

None.

## Duplicates / conflicts

None. One reviewer.

## Evidence

The review prompt listed no screenshots under `evidence/`. The task kitchen has no `evidence/` directory and no image files. No screenshot was viewed. The task Notes mention a screenshot of `ganda kanban --help` that Steve reported; that file is not in this worktree.

What was checked instead, by reading the diff, the emitters, the tests, and the TimeWarp.Terminal 2.0.0-beta.6 XML docs:

- All seven help tables in `help-emitter.cs` (Commands, REPL, Parameters, Options) and `route-help-emitter.cs` (Parameters, Options, group Commands). `EmitSharedPrefixHelpChecks` calls `EmitRouteHelpContent`, so shared-prefix help uses the updated parameter and option tables. No emitter still calls `AddColumn`.
- `AddKeyColumn` sets `TableColumn.Shrink` to false. `AddTextColumn` sets `TableColumn.Grow` to true and leaves `Shrink` true. Truncation uses the ellipsis marker U+2026. The package pin in `Directory.Packages.props` is TimeWarp.Terminal 2.0.0-beta.6. `TimeWarp.Nuru` references that package without `PrivateAssets="all"`, so consumer compilations see the methods and the emitted calls add no usings or type names.
- The three tests in `help-02-table-formatting.cs` at `WindowWidth = 60`. The root test's `--capabilities --group-filter <group>` string is emitted only as an options-table row. The group test's `synchronize-settings` text is the command cell. Description tails are asserted absent, `…` is asserted present, and no line may be wider than 60.
- `Should_list_the_mcp_route_in_help_when_added` in `mcphost-01b-tools-protocol.cs`. `BuiltInFlags.McpRouteForm` is `mcp`, emitted only as the options row. The new assertion is the one the fix-pass note specifies. The block-bodied lambda at the `mh-term` handler is still in the committed file.
- `<Version>` is `4.0.0-beta.22` in `source/Directory.Build.props`. The audit commit moves the published-package proof pin `TimeWarp.Nuru` from 4.0.0-beta.20 to 4.0.0-beta.21. That pin is the last released package, not the version this branch builds.
- The implementer's `## Results` and `### How to validate` record `./bin/dev build` and the help runfile counts, and the fix pass records a second build plus the MCP test. Those gates were not re-run.
