#region Purpose
// Data model for multiline REPL input: lines + (Line, Column) cursor, with mapping
// to/from linear string positions.
#endregion

#region Design
// The linear-position domain (PositionToCursor, CursorToPosition, TotalLength) counts
// exactly ONE character per line break, and GetFullText() joins with '\n' to match —
// linear positions must index into that string. Environment.NewLine is only valid as
// an explicit display separator via GetFullText(string); using it as the internal
// representation broke cursor mapping on Windows.
// SetText and InsertText accept any newline style (\r\n, \n, \r) on input and split
// the same way: a CRLF pair is one break, not two.
// - GetFullText() uses a single-character separator by contract; use GetFullText(string) for a
//   display separator such as Environment.NewLine.
// - PositionToCursor past the end returns the end of the buffer; each line break counts as one
//   character in linear positions. Backspace at column 0 merges with the previous line, Delete at
//   end of line merges with the next. SetText leaves the cursor at the end of the last line.
// - SetCursor throws ArgumentOutOfRangeException for an invalid position.
#endregion

namespace TimeWarp.Nuru;

public readonly record struct MultilineCursor(int Line, int Column)
{
  public static MultilineCursor Start => new(0, 0);
}

public sealed class MultilineBuffer
{
  private readonly List<string> LineList = [""];

  private static readonly string[] NewlineSeparators = ["\r\n", "\n", "\r"];

  public IReadOnlyList<string> Lines => LineList;

  public MultilineCursor Cursor { get; private set; } = MultilineCursor.Start;

  public int LineCount => LineList.Count;

  public bool IsMultiline => LineList.Count > 1;

  public string CurrentLine => LineList[Cursor.Line];

  public string GetFullText() => string.Join('\n', LineList);

  public string GetFullText(string separator) => string.Join(separator, LineList);

  public void Clear()
  {
    LineList.Clear();
    LineList.Add(string.Empty);
    Cursor = MultilineCursor.Start;
  }

  public void SetText(string text)
  {
    LineList.Clear();

    if (string.IsNullOrEmpty(text))
    {
      LineList.Add(string.Empty);
      Cursor = MultilineCursor.Start;
      return;
    }

    string[] splitLines = SplitLines(text);
    LineList.AddRange(splitLines);

    Cursor = new MultilineCursor(LineList.Count - 1, LineList[^1].Length);
  }

  public void InsertCharacter(char c)
  {
    string line = LineList[Cursor.Line];
    int col = Cursor.Column;

    LineList[Cursor.Line] = line[..col] + c + line[col..];
    Cursor = new MultilineCursor(Cursor.Line, col + 1);
  }

  public void InsertText(string text)
  {
    if (string.IsNullOrEmpty(text))
      return;

    string[] splitLines = SplitLines(text);

    InsertSegment(splitLines[0]);
    for (int i = 1; i < splitLines.Length; i++)
    {
      AddLine();
      InsertSegment(splitLines[i]);
    }
  }

  public bool DeleteCharacterBefore()
  {
    if (Cursor.Column > 0)
    {
      string line = LineList[Cursor.Line];
      LineList[Cursor.Line] = line[..(Cursor.Column - 1)] + line[Cursor.Column..];
      Cursor = new MultilineCursor(Cursor.Line, Cursor.Column - 1);
      return true;
    }

    if (Cursor.Line > 0)
    {
      string currentLine = LineList[Cursor.Line];
      int prevLineLength = LineList[Cursor.Line - 1].Length;
      LineList[Cursor.Line - 1] += currentLine;
      LineList.RemoveAt(Cursor.Line);
      Cursor = new MultilineCursor(Cursor.Line - 1, prevLineLength);
      return true;
    }

    return false;
  }

  public bool DeleteCharacterAt()
  {
    string line = LineList[Cursor.Line];

    if (Cursor.Column < line.Length)
    {
      LineList[Cursor.Line] = line[..Cursor.Column] + line[(Cursor.Column + 1)..];
      return true;
    }

    if (Cursor.Line < LineList.Count - 1)
    {
      LineList[Cursor.Line] += LineList[Cursor.Line + 1];
      LineList.RemoveAt(Cursor.Line + 1);
      return true;
    }

    return false;
  }

  public void AddLine()
  {
    string line = LineList[Cursor.Line];
    string beforeCursor = line[..Cursor.Column];
    string afterCursor = line[Cursor.Column..];

    LineList[Cursor.Line] = beforeCursor;
    LineList.Insert(Cursor.Line + 1, afterCursor);
    Cursor = new MultilineCursor(Cursor.Line + 1, 0);
  }

  public bool MoveCursorLeft()
  {
    if (Cursor.Column > 0)
    {
      Cursor = new MultilineCursor(Cursor.Line, Cursor.Column - 1);
      return true;
    }

    if (Cursor.Line > 0)
    {
      Cursor = new MultilineCursor(Cursor.Line - 1, LineList[Cursor.Line - 1].Length);
      return true;
    }

    return false;
  }

  public bool MoveCursorRight()
  {
    if (Cursor.Column < LineList[Cursor.Line].Length)
    {
      Cursor = new MultilineCursor(Cursor.Line, Cursor.Column + 1);
      return true;
    }

    if (Cursor.Line < LineList.Count - 1)
    {
      Cursor = new MultilineCursor(Cursor.Line + 1, 0);
      return true;
    }

    return false;
  }

  public void MoveCursorToLineStart()
  {
    Cursor = new MultilineCursor(Cursor.Line, 0);
  }

  public void MoveCursorToLineEnd()
  {
    Cursor = new MultilineCursor(Cursor.Line, LineList[Cursor.Line].Length);
  }

  public void MoveCursorToStart()
  {
    Cursor = MultilineCursor.Start;
  }

  public void MoveCursorToEnd()
  {
    Cursor = new MultilineCursor(LineList.Count - 1, LineList[^1].Length);
  }

  public void SetCursor(int line, int column)
  {
    if (line < 0 || line >= LineList.Count)
      throw new ArgumentOutOfRangeException(nameof(line), $"Line {line} is out of range [0, {LineList.Count - 1}]");

    int maxCol = LineList[line].Length;
    if (column < 0 || column > maxCol)
      throw new ArgumentOutOfRangeException(nameof(column), $"Column {column} is out of range [0, {maxCol}]");

    Cursor = new MultilineCursor(line, column);
  }

  public MultilineCursor PositionToCursor(int position)
  {
    int remaining = position;
    for (int line = 0; line < LineList.Count; line++)
    {
      int lineLength = LineList[line].Length;
      if (remaining <= lineLength)
        return new MultilineCursor(line, remaining);

      remaining -= lineLength + 1;
    }

    return new MultilineCursor(LineList.Count - 1, LineList[^1].Length);
  }

  public int CursorToPosition(MultilineCursor cursor)
  {
    int position = 0;
    for (int line = 0; line < cursor.Line; line++)
      position += LineList[line].Length + 1;

    position += cursor.Column;
    return position;
  }

  public int TotalLength
  {
    get
    {
      if (LineList.Count == 0) return 0;
      int total = 0;
      foreach (string line in LineList)
      {
        total += line.Length;
      }

      total += LineList.Count - 1;
      return total;
    }
  }

  private static string[] SplitLines(string text) =>
    text.Split(NewlineSeparators, StringSplitOptions.None);

  private void InsertSegment(string segment)
  {
    if (segment.Length == 0)
      return;

    string line = LineList[Cursor.Line];
    int col = Cursor.Column;
    LineList[Cursor.Line] = line[..col] + segment + line[col..];
    Cursor = new MultilineCursor(Cursor.Line, col + segment.Length);
  }
}
