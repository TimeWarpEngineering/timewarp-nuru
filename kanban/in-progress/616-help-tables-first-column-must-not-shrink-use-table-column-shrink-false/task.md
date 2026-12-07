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

## Checklist

- [ ] `source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs`: emit the first
      column of each table as `new TableColumn("…") { Shrink = false }`:
      Commands (~153, ~182), Parameters `Name` (~280), Options (~380). Add `Grow = true` to the
      Description column(s).
- [ ] `source/timewarp-nuru-analyzers/generators/emitters/route-help-emitter.cs`: the same for
      Parameters (~227), Options (~273), Commands (~400).
- [ ] Use fully qualified `global::TimeWarp.Terminal.TableColumn` in emitted code (or confirm the
      generated usings), so consumer builds do not break.
- [ ] Parameters table: the short Required/Type columns should not shrink to unreadable either.
- [ ] Test in `tests/timewarp-nuru-tests/help/` (see `help-02-table-formatting.cs`): at a narrow
      width (e.g. 80 columns) with a long description, the first-column text is not
      truncated and the description is.
- [ ] Version bump for a release (consumer: timewarp-ganda pins Nuru 4.0.0-beta.21).

## Notes

- Reported by Steve 2026-12-08 with a screenshot of `ganda kanban --help` (ganda
  1.0.0-beta.39): the Commands column showed `a…`/`b…`/`c…` and the Options column was cut
  off at `--capabilities --group-filter <gr…`.
- Ganda has no custom help rendering. After the Nuru release, ganda needs a Nuru bump (a
  separate ganda task).
- Terminal API: `source/timewarp-terminal/widgets/table-column.cs` (`Shrink` line 156,
  `Grow` 138, `MaxWidth` 90). `TableBuilder.AddColumn(TableColumn)` is in `table-builder.cs:61`.

## Session

- Created: 46559ffb-7b1c-4d51-b5fc-44d761dced88 (2026-12-07)
