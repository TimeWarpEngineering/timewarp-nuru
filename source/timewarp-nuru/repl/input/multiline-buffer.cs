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
  public static MultilineCursor StartMultilineCursor => new(0, 0);
}

public sealed class MultilineBuffer
{
  private readonly List<string> LineList = [""];

  private static readonly string[] NewlineSeparators = ["\r\n", "\n", "\r"];

  public IReadOnlyList<string> Lines => LineList;

  public MultilineCursor MultilineCursor { get; private set; } = MultilineCursor.StartMultilineCursor;

  public int LineCount => LineList.Count;

  public bool IsMultiline => LineList.Count > 1;

  public string CurrentLine => LineList[MultilineCursor.Line];

  public string GetFullText() => string.Join('\n', LineList);

  public string GetFullText(string separator) => string.Join(separator, LineList);

  public void Clear()
  {
    LineList.Clear();
    LineList.Add(string.Empty);
    MultilineCursor = MultilineCursor.StartMultilineCursor;
  }

  public void SetText(string text)
  {
    LineList.Clear();

    if (string.IsNullOrEmpty(text))
    {
      LineList.Add(string.Empty);
      MultilineCursor = MultilineCursor.StartMultilineCursor;
      return;
    }

    string[] splitLines = SplitLines(text);
    LineList.AddRange(splitLines);

    MultilineCursor = new MultilineCursor(LineList.Count - 1, LineList[^1].Length);
  }

  public void InsertCharacter(char c)
  {
    string line = LineList[MultilineCursor.Line];
    int col = MultilineCursor.Column;

    LineList[MultilineCursor.Line] = line[..col] + c + line[col..];
    MultilineCursor = new MultilineCursor(MultilineCursor.Line, col + 1);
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
    if (MultilineCursor.Column > 0)
    {
      string line = LineList[MultilineCursor.Line];
      LineList[MultilineCursor.Line] = line[..(MultilineCursor.Column - 1)] + line[MultilineCursor.Column..];
      MultilineCursor = new MultilineCursor(MultilineCursor.Line, MultilineCursor.Column - 1);
      return true;
    }

    if (MultilineCursor.Line > 0)
    {
      string currentLine = LineList[MultilineCursor.Line];
      int prevLineLength = LineList[MultilineCursor.Line - 1].Length;
      LineList[MultilineCursor.Line - 1] += currentLine;
      LineList.RemoveAt(MultilineCursor.Line);
      MultilineCursor = new MultilineCursor(MultilineCursor.Line - 1, prevLineLength);
      return true;
    }

    return false;
  }

  public bool DeleteCharacterAt()
  {
    string line = LineList[MultilineCursor.Line];

    if (MultilineCursor.Column < line.Length)
    {
      LineList[MultilineCursor.Line] = line[..MultilineCursor.Column] + line[(MultilineCursor.Column + 1)..];
      return true;
    }

    if (MultilineCursor.Line < LineList.Count - 1)
    {
      LineList[MultilineCursor.Line] += LineList[MultilineCursor.Line + 1];
      LineList.RemoveAt(MultilineCursor.Line + 1);
      return true;
    }

    return false;
  }

  public void AddLine()
  {
    string line = LineList[MultilineCursor.Line];
    string beforeCursor = line[..MultilineCursor.Column];
    string afterCursor = line[MultilineCursor.Column..];

    LineList[MultilineCursor.Line] = beforeCursor;
    LineList.Insert(MultilineCursor.Line + 1, afterCursor);
    MultilineCursor = new MultilineCursor(MultilineCursor.Line + 1, 0);
  }

  public bool MoveCursorLeft()
  {
    if (MultilineCursor.Column > 0)
    {
      MultilineCursor = new MultilineCursor(MultilineCursor.Line, MultilineCursor.Column - 1);
      return true;
    }

    if (MultilineCursor.Line > 0)
    {
      MultilineCursor = new MultilineCursor(MultilineCursor.Line - 1, LineList[MultilineCursor.Line - 1].Length);
      return true;
    }

    return false;
  }

  public bool MoveCursorRight()
  {
    if (MultilineCursor.Column < LineList[MultilineCursor.Line].Length)
    {
      MultilineCursor = new MultilineCursor(MultilineCursor.Line, MultilineCursor.Column + 1);
      return true;
    }

    if (MultilineCursor.Line < LineList.Count - 1)
    {
      MultilineCursor = new MultilineCursor(MultilineCursor.Line + 1, 0);
      return true;
    }

    return false;
  }

  public void MoveCursorToLineStart()
  {
    MultilineCursor = new MultilineCursor(MultilineCursor.Line, 0);
  }

  public void MoveCursorToLineEnd()
  {
    MultilineCursor = new MultilineCursor(MultilineCursor.Line, LineList[MultilineCursor.Line].Length);
  }

  public void MoveCursorToStart()
  {
    MultilineCursor = MultilineCursor.StartMultilineCursor;
  }

  public void MoveCursorToEnd()
  {
    MultilineCursor = new MultilineCursor(LineList.Count - 1, LineList[^1].Length);
  }

  public void SetCursor(int line, int column)
  {
    if (line < 0 || line >= LineList.Count)
      throw new ArgumentOutOfRangeException(nameof(line), $"Line {line} is out of range [0, {LineList.Count - 1}]");

    int maxCol = LineList[line].Length;
    if (column < 0 || column > maxCol)
      throw new ArgumentOutOfRangeException(nameof(column), $"Column {column} is out of range [0, {maxCol}]");

    MultilineCursor = new MultilineCursor(line, column);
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

  public int CursorToPosition(MultilineCursor multilineCursor)
  {
    int position = 0;
    for (int line = 0; line < multilineCursor.Line; line++)
      position += LineList[line].Length + 1;

    position += multilineCursor.Column;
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

    string line = LineList[MultilineCursor.Line];
    int col = MultilineCursor.Column;
    LineList[MultilineCursor.Line] = line[..col] + segment + line[col..];
    MultilineCursor = new MultilineCursor(MultilineCursor.Line, col + segment.Length);
  }
}
