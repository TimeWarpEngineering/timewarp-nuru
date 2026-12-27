#region Purpose
// Maps a single-line REPL prompt-plus-input onto wrapped terminal rows and columns.
#endregion

#region Design
// Terminals wrap at WindowWidth: column = visualIndex % width, rowOffset = visualIndex / width.
// Occupied rows are ceil(displayLength / width) and at least 1, so an empty prompt line is still
// one row. RowsToClear uses the max of previous and next occupancy so shrinking a wrapped line
// erases stale characters on vacated rows. WindowWidth <= 0 is treated as 1 to avoid divide-by-zero.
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

  public static int StartRow(int currentTop, int lastCursorVisualIndex, int windowWidth)
  {
    (_, int rowOffset) = MapCursor(lastCursorVisualIndex, windowWidth);
    int startRow = currentTop - rowOffset;
    return startRow < 0 ? 0 : startRow;
  }

  public static int RowsToClear(int previousDisplayLength, int nextDisplayLength, int windowWidth)
  {
    int previousRows = OccupiedRowCount(previousDisplayLength, windowWidth);
    int nextRows = OccupiedRowCount(nextDisplayLength, windowWidth);
    return previousRows > nextRows ? previousRows : nextRows;
  }
}
