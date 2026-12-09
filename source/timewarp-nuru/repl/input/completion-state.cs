#region Purpose
// Tracks the state of tab-completion cycling in the REPL.
#endregion

#region Design
// - BeginCycle saves the original input and cursor so cycling can restore them; Reset clears it.
//   IsActive is true while OriginalInput is set. Index -1 means no candidate is selected yet.
#endregion

namespace TimeWarp.Nuru;

internal sealed class CompletionState
{
  public List<string> Candidates { get; } = [];

  public int Index { get; set; } = -1;

  public string? OriginalInput { get; set; }

  public int OriginalCursor { get; set; }

  public bool IsActive => OriginalInput is not null;

  public bool HasCandidates => Candidates.Count > 0;

  public void Reset()
  {
    Candidates.Clear();
    Index = -1;
    OriginalInput = null;
    OriginalCursor = 0;
  }

  public void BeginCycle(string input, int cursor)
  {
    OriginalInput = input;
    OriginalCursor = cursor;
  }
}
