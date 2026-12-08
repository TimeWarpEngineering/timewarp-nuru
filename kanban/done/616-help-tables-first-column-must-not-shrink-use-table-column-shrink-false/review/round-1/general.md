# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** branch `task/616-help-tables-first-column-must-not-shrink-use-table` vs `master` (merge-base `4f1dc1dd`). Product diff: both help emitters, `help-02-table-formatting.cs`, and `<Version>` in `source/Directory.Build.props`.

## Summary

Generated help now keeps identifier columns at their natural width and lets Description take the squeeze. Every `WriteTable` in `help-emitter.cs` and `route-help-emitter.cs` uses `AddKeyColumn` for Command, Option, Name, Required, and Type, and `AddTextColumn` for Description. Those methods are on the pinned TimeWarp.Terminal 2.0.0-beta.6 package: `AddKeyColumn` sets `Shrink = false`, and `AddTextColumn` sets `Grow = true` (its `Shrink` stays true, so the description truncates with `…`). The emitted calls stay on `TableBuilder`, which the help code already used, so consumer builds gain no usings or type names. Shared-prefix help prints through `EmitRouteHelpContent`, so it gets the same columns. The three new tests render at `WindowWidth = 60` for root help, per-route help, and group help. The root assertions check strings that appear only in the table, including the reported options cell `--capabilities --group-filter <group>`. Recorded `## Results` cover `./bin/dev build` and the help runfiles, including 13/13 on `help-02-table-formatting.cs`. The goal restatement matches the original task. No findings.

## Issues

None.
