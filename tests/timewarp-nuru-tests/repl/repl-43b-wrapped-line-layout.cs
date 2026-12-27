#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Checks row counts and cursor positions for wrapped REPL input.
#endregion

#region Design
// Cursor math on wrapped lines counts the prompt width: a prompt of 2 plus 25 chars is visual position 27 on
// width 20, so column 7 on row offset 1. An exact multiple of the width lands at column 0 of the next row,
// which the old code skipped.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.WrappedLineRedraw
{

[TestTag("REPL")]
public class WrappedLineLayoutTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WrappedLineLayoutTests>();

  public static async Task Occupied_row_count_is_at_least_one_for_empty_display()
  {
    WrappedLineLayout.OccupiedRowCount(0, 80).ShouldBe(1);
    WrappedLineLayout.OccupiedRowCount(-1, 80).ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task Occupied_row_count_uses_ceiling_division()
  {
    WrappedLineLayout.OccupiedRowCount(1, 80).ShouldBe(1);
    WrappedLineLayout.OccupiedRowCount(80, 80).ShouldBe(1);
    WrappedLineLayout.OccupiedRowCount(81, 80).ShouldBe(2);
    WrappedLineLayout.OccupiedRowCount(160, 80).ShouldBe(2);
    WrappedLineLayout.OccupiedRowCount(161, 80).ShouldBe(3);
    await Task.CompletedTask;
  }

  public static async Task Occupied_row_count_treats_non_positive_width_as_one()
  {
    WrappedLineLayout.OccupiedRowCount(5, 0).ShouldBe(5);
    WrappedLineLayout.OccupiedRowCount(5, -3).ShouldBe(5);
    await Task.CompletedTask;
  }

  public static async Task Map_cursor_splits_visual_index_into_column_and_row_offset()
  {
    WrappedLineLayout.MapCursor(0, 20).ShouldBe((0, 0));
    WrappedLineLayout.MapCursor(19, 20).ShouldBe((19, 0));
    WrappedLineLayout.MapCursor(20, 20).ShouldBe((0, 1));
    WrappedLineLayout.MapCursor(27, 20).ShouldBe((7, 1));
    WrappedLineLayout.MapCursor(-4, 20).ShouldBe((0, 0));
    await Task.CompletedTask;
  }

  public static async Task Start_row_subtracts_last_cursor_row_offset()
  {
    WrappedLineLayout.StartRow(currentTop: 5, lastCursorVisualIndex: 2, windowWidth: 80).ShouldBe(5);
    WrappedLineLayout.StartRow(currentTop: 1, lastCursorVisualIndex: 20, windowWidth: 20).ShouldBe(0);
    WrappedLineLayout.StartRow(currentTop: 0, lastCursorVisualIndex: 40, windowWidth: 20).ShouldBe(0);
    await Task.CompletedTask;
  }
}
}
