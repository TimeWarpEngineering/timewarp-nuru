# Help tables: first column must not shrink (use TableColumn Shrink=false)

## Description

In generated help, the first column of the Options, Commands and Parameters tables shrinks
until it is unreadable. In a narrow terminal, `ganda kanban --help` shows the command names
as `a…`, `b…`, `c…` while the Description column keeps its width. The first column is the
one the reader needs, so it must keep its natural width, and Description should wrap or
truncate instead.

TimeWarp.Terminal 2.0.0-beta.5+ (Flexbox column sizing, terminal PR #61 / task 049) adds
`TableColumn.Shrink` (default `true`) and `Grow`. Nuru already pins Terminal 2.0.0-beta.6
(`Directory.Packages.props:27`). The source-generated help never uses these: every column
is a plain `.AddColumn("...")`.

## Goal (implementer restatement)

Generated help tables must keep their first column readable in a narrow terminal. The key
columns are Command, Option, and the parameter Name, Required, and Type columns. They keep
their natural content width (`Shrink = false`). The Description column absorbs the squeeze:
it grows into spare width and truncates with an ellipsis when the row does not fit.

Acceptance criteria:

- Root help (`help-emitter.cs`), with its Commands, REPL, Parameters, and Options tables, and
  per-route and group help (`route-help-emitter.cs`), with its Parameters, Options, and
  Commands tables, emit key columns as non-shrinking and Description as growing.
- The emitted code compiles in consumer builds with no new usings or type references.
- A test renders help at a narrow width (60 columns) with long descriptions. It shows the
  first-column text whole, truncates the description with `…`, and writes no line wider than
  the window. The test covers root, per-route, and group help.
- The package version goes up for a release (4.0.0-beta.21 to 4.0.0-beta.22).

## Checklist

- [x] `source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs`: emit the first
      column of each table as `new TableColumn("…") { Shrink = false }`:
      Commands (~153, ~182), Parameters `Name` (~280), Options (~380). Add `Grow = true` to the
      Description column(s).
- [x] `source/timewarp-nuru-analyzers/generators/emitters/route-help-emitter.cs`: the same for
      Parameters (~227), Options (~273), Commands (~400).
- [x] Use fully qualified `global::TimeWarp.Terminal.TableColumn` in emitted code (or confirm the
      generated usings), so consumer builds do not break.
- [x] Parameters table: the short Required/Type columns should not shrink to unreadable either.
- [x] Test in `tests/timewarp-nuru-tests/help/` (see `help-02-table-formatting.cs`): at a narrow
      width (e.g. 80 columns) with a long description, the first-column text is not
      truncated and the description is.
- [x] Version bump for a release (consumer: timewarp-ganda pins Nuru 4.0.0-beta.21).

## Review

- Round 1: Done
- Round 2: Done
## Notes

- Reported by Steve 2026-12-08 with a screenshot of `ganda kanban --help` (ganda
  1.0.0-beta.39): the Commands column showed `a…`/`b…`/`c…` and the Options column was cut
  off at `--capabilities --group-filter <gr…`.
- Ganda has no custom help rendering. After the Nuru release, ganda needs a Nuru bump (a
  separate ganda task).
- Terminal API: `source/timewarp-terminal/widgets/table-column.cs` (`Shrink` line 156,
  `Grow` 138, `MaxWidth` 90). `TableBuilder.AddColumn(TableColumn)` is in `table-builder.cs:61`.

## Results

Generated help now keeps the first column of every help table at its natural width. Commands,
options, and parameter names no longer collapse to `a…` in a narrow terminal. The help and
route-help emitters now emit `.AddKeyColumn(...)` (TimeWarp.Terminal `Shrink = false`) for the
Command, Option, Name, Required, and Type columns. They emit `.AddTextColumn("Description")`
(`Grow = true`) for Description, so the description truncates with `…` instead. Both are
`TableBuilder` methods in TimeWarp.Terminal 2.0.0-beta.6 (already pinned), so the emitted code
adds no type references or usings. The package version is now 4.0.0-beta.22 so timewarp-ganda
can pick up the fix.

Changes:

- `source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs`: Commands, REPL,
  Parameters (Name, Required, Type), and Options tables.
- `source/timewarp-nuru-analyzers/generators/emitters/route-help-emitter.cs`: per-route
  Parameters and Options tables, and the group Commands table.
- `tests/timewarp-nuru-tests/help/help-02-table-formatting.cs`: three tests at
  `WindowWidth = 60`, for root help, per-route help, and group help.
- `source/Directory.Build.props`: version 4.0.0-beta.21 to 4.0.0-beta.22.

Notes:

- The source generator does not resolve a `const` passed to `.WithDescription(...)`. The
  description is emitted empty. This is existing behavior and out of scope here, so the tests
  use string literals.
- `help-10-configure-help-filtering.cs` fails to compile as a standalone runfile with RCS1021
  at line 28. That is existing on this branch's base and unrelated to this change (the file is
  untouched).

### How to validate

Gates run:

- `./bin/dev build`: succeeded, 0 warnings, 0 errors.
- `ganda runfile cache --clear`, then each file below with `dotnet run --file <file>`, one at a
  time. This repo's `dev test` takes no file arguments.
- `tests/timewarp-nuru-tests/help/help-02-table-formatting.cs`: 13/13 passed. With the old
  emitters, the 3 new tests fail (10/13).
- `tests/timewarp-nuru-tests/help/help-01-per-route-help.cs`: 11/11 passed.
- `tests/timewarp-nuru-tests/help/help-01b-per-route-help-shared-prefix.cs`: 8/8 passed.
- `tests/timewarp-nuru-tests/help/help-02-default-route-help.cs`: 6/6 passed.
- `tests/timewarp-nuru-tests/help/help-03-endpoint-default-route-help.cs`: 4/4 passed.
- `tests/timewarp-nuru-tests/help/help-04-group-level-help.cs`: 6/6 passed.
- `tests/timewarp-nuru-tests/help/help-05-issue179-required-param.cs`: 1/1 passed.
- `tests/timewarp-nuru-tests/help/help-06-parameter-only-route-help.cs`: 7/7 passed.
- `tests/timewarp-nuru-tests/help/help-07-description-special-chars.cs`: 3/3 passed.
- `tests/timewarp-nuru-tests/help/help-08-route-examples.cs`: 8/8 passed.
- `tests/timewarp-nuru-tests/help/help-09-unicode-newline-escapes.cs`: 4/4 passed.
- `tests/timewarp-nuru-tests/help/help-10-configure-help-filtering.cs`: build error RCS1021
  (existing, file untouched). CI multi-mode runs it.
- `tests/timewarp-nuru-tests/help/help-11-root-default-route-parameters.cs`: 6/6 passed.
- No package reference changed, so `deps check` does not apply.

Fix pass (CI red on PR #447, `test-multi`):

- `tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs`:
  `Should_list_the_mcp_route_in_help_when_added` now finds the `mcp` help row and accepts a
  description that ends in `…` when the text before it is a prefix of the full description.
  The 616 layout is intended, so the test changed and not the layout.
- `./bin/dev build`: succeeded.
- `dotnet run --file tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs`: as a
  standalone runfile it does not compile on this base (RCS1021 at line 213, an existing
  block-bodied lambda that must stay a block because `ITerminal.WriteLine` returns the
  terminal). With that line made expression-bodied only for a local run,
  `Should_list_the_mcp_route_in_help_when_added` passed (the one other failure came from that
  temporary edit; it was reverted). CI multi-mode runs the file as committed.
- The other help-output tests use short descriptions that the CI run did not flag.

Smoke: build any Nuru app against 4.0.0-beta.22 (for example ganda after its Nuru bump) and
run `<app> --help` in an 80-column terminal, or `<app> <group> --help`.
Expect: the Command and Option names are whole (`--capabilities --group-filter <group>` is
not cut off), and the Description column ends in `…` when it does not fit.

### Review

Round 1 (general, effort 2) raised no findings. Round 2 re-reviewed the branch after the CI fix pass (the MCP help assertion). Roster: general. Effort: 2. Final counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No wontfix and no escalation. The implementer restatement matches the original task; no misread under Learnings.

Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Round 1 stays at `review/round-1/`.

## Session

- Created: 46559ffb-7b1c-4d51-b5fc-44d761dced88 (2026-12-07)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 708ff2cf-a339-442b-80ea-169970e80e65, max-turns 500, Done — 2026-12-07T22:51:49Z
- Review oracle: grok, effort 2, roster general, round 1, disposition clean (2026-12-08). Print mode; no vendor session id on the prompt.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a252b4-ce6a-7311-b163-6fd603147b34, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-07T22:56:37Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8443d987-bedd-428b-84e1-b156d9c1354b, max-turns 500, Done — 2026-12-08T01:59:28Z
- Review oracle: grok 4.7, effort 2, roster general, round 2, disposition clean (2026-12-08). Session `01a25360-a0a4-7a00-af30-e87d1add7e07`, print mode, max-turns 120. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25360-a0a4-7a00-af30-e87d1add7e07, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-08T02:04:46Z

## Parked

2026-12-07 at merge: PR #447 CI is red; refusing merge. check 'test-multi' (run 47939724437) concluded failure.

No failing command output.

## Fix pass (CI red on PR #447)

`test-multi` fails in `tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs`,
`Should_list_the_mcp_route_in_help_when_added`. Root cause (reproduced locally): with the first
column at natural width, the test terminal truncates the description with `…`:

```
│ mcp                                   │ Serve the routes as MCP tools over … │
```

The 616 behaviour is intended. Fix the test, not the layout: find the `mcp` help row, and if its
description ends with `…`, assert the text before `…` is a non-empty prefix of
"Serve the routes as MCP tools over stdio"; otherwise assert the full string. Grep the other
help-output tests for full-description `OutputContains` checks that can truncate the same way.
