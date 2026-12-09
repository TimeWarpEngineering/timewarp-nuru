#region Purpose
// Emacs-style kill ring: a circular buffer of killed text for yank and yank-pop.
#endregion

#region Design
// Capacity-bounded circular buffer: the oldest entry is overwritten when full, so memory stays fixed
// without any eviction bookkeeping. Yank position is a separate cursor into the ring that any new
// Add resets, which is what limits YankPop to the moment right after a yank.
// Empty text is ignored so a no-op kill never creates a blank entry or breaks append chaining.
// The ring holds only text killed inside the REPL; the OS clipboard is a separate channel.
// - Consecutive kills append to the same entry (Append) rather than creating a new one.
// - Yank returns the newest entry; YankPop steps backward, wrapping from the oldest to the newest,
//   and is only valid directly after a yank (CanYankPop). Head is the next write slot, so when the
//   ring is not full valid entries are indices 0..Count-1; when full every index is valid and
//   stepping back uses modular arithmetic.
// - ResetYankPosition is called by any non-yank command.
#endregion

namespace TimeWarp.Nuru;

public sealed class KillRing
{
  private readonly string[] Ring;
  private readonly int Capacity;
  private int Head;
  private int Count;
  private int YankIndex;

  public const int DefaultCapacity = 10;

  public KillRing(int capacity = DefaultCapacity)
  {
    if (capacity <= 0)
      throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive");

    Capacity = capacity;
    Ring = new string[capacity];
    Head = 0;
    Count = 0;
    YankIndex = -1;
  }

  public int ItemCount => Count;

  public bool IsEmpty => Count == 0;

  public void Add(string text)
  {
    if (string.IsNullOrEmpty(text))
      return;

    Ring[Head] = text;
    Head = (Head + 1) % Capacity;

    if (Count < Capacity)
      Count++;

    YankIndex = -1;
  }

  public void AppendToLast(string text, bool prepend = false)
  {
    if (string.IsNullOrEmpty(text))
      return;

    if (Count == 0)
    {
      Add(text);
      return;
    }

    int lastIndex = (Head - 1 + Capacity) % Capacity;
    Ring[lastIndex] = prepend
      ? text + Ring[lastIndex]
      : Ring[lastIndex] + text;
  }

  public string? Yank()
  {
    if (Count == 0)
      return null;

    YankIndex = (Head - 1 + Capacity) % Capacity;
    return Ring[YankIndex];
  }

  public string? YankPop()
  {
    if (Count == 0 || YankIndex < 0)
      return null;

    int newestIndex = (Head - 1 + Capacity) % Capacity;

    if (Count < Capacity)
    {
      if (YankIndex == 0)
        YankIndex = Count - 1;
      else
        YankIndex--;
    }
    else
    {
      YankIndex = (YankIndex - 1 + Capacity) % Capacity;
    }

    return Ring[YankIndex];
  }

  public void ResetYankPosition()
  {
    YankIndex = -1;
  }

  public bool CanYankPop => YankIndex >= 0;

  public void Clear()
  {
    Array.Clear(Ring);
    Head = 0;
    Count = 0;
    YankIndex = -1;
  }
}
