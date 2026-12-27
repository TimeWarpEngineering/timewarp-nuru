#region Purpose
// Maps REPL prompts and input onto wrapped terminal rows and columns.
#endregion

#region Design
// Terminals wrap at WindowWidth: column = visualIndex % width, rowOffset = visualIndex / width.
// Occupied rows are ceil(displayLength / width) and at least 1, so an empty prompt line is still
// one row. Only visible rows contribute to the cursor offset.
// WindowWidth <= 0 is treated as 1 to avoid divide-by-zero.
// Display length is visible characters (prompt.Length + input.Length), not ANSI-coded string length.
#endregion

namespace TimeWarp.Nuru;

internal static class WrappedLineLayout
{
  public static int EffectiveWindowWidth(int windowWidth) => windowWidth > 0 ? windowWidth : 1;

  public static int OccupiedRowCount(int displayLength, int windowWidth)
  {
    int width = EffectiveWindowWidth(windowWidth);
    if (displayLength <= 0)
      return 1;

    return (displayLength + width - 1) / width;
  }

  public static (int Column, int RowOffset) MapCursor(int visualIndex, int windowWidth)
  {
    int width = EffectiveWindowWidth(windowWidth);
    int safeIndex = visualIndex < 0 ? 0 : visualIndex;
    return (safeIndex % width, safeIndex / width);
  }

  public static int NextLine(int index, int width) => OccupiedRowCount(index, width) * width;

  public static int StartRow(int currentTop, int lastCursorVisualIndex, int windowWidth, int hiddenRows = 0)
  {
    (_, int rowOffset) = MapCursor(lastCursorVisualIndex, windowWidth);
    int startRow = currentTop - Math.Max(0, rowOffset - hiddenRows);
    return startRow < 0 ? 0 : startRow;
  }
}
