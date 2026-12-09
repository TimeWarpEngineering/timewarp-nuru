#region Purpose
// Text selection model for the REPL reader: an anchor plus a moving cursor.
#endregion

#region Design
// Anchor is fixed where selection started; Cursor moves. Start/End normalize to min/max, so Start
// <= End. GetClampedBounds clamps both ends to [0, textLength]; clamping is monotonic, so the
// result is always safe to slice even when a stale selection outruns a shorter buffer.
// Extend with no anchor starts the selection at the current cursor.
#endregion

namespace TimeWarp.Nuru;

internal sealed class Selection
{
  public int Anchor { get; set; } = -1;

  public int Cursor { get; set; } = -1;

  public bool IsActive => Anchor >= 0 && Cursor >= 0 && Anchor != Cursor;

  public int Start => Math.Min(Anchor, Cursor);

  public int End => Math.Max(Anchor, Cursor);

  public int Length => IsActive ? End - Start : 0;

  public string GetSelectedText(string text)
  {
    if (!IsActive || string.IsNullOrEmpty(text))
      return string.Empty;

    (int start, int end) = GetClampedBounds(text.Length);

    if (start >= end)
      return string.Empty;

    return text[start..end];
  }

  public (int Start, int End) GetClampedBounds(int textLength)
  {
    int start = Math.Clamp(Start, 0, textLength);
    int end = Math.Clamp(End, 0, textLength);
    return (start, end);
  }

  public void StartAt(int position)
  {
    Anchor = position;
    Cursor = position;
  }

  public void ExtendTo(int newCursor)
  {
    if (Anchor < 0)
      Anchor = Cursor >= 0 ? Cursor : newCursor;

    Cursor = newCursor;
  }

  public void Clear()
  {
    Anchor = -1;
    Cursor = -1;
  }

  public bool IsValidFor(int textLength)
  {
    if (!IsActive)
      return true;

    return Start >= 0 && End <= textLength;
  }
}
