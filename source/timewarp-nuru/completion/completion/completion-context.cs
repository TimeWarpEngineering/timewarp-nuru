#region Purpose
// Record describing what the user has typed so far when a completion request arrives.
#endregion

#region Design
// - CursorPosition is the zero-based index of the argument being completed; Args are the words
//   typed so far.
// - HasTrailingSpace means the input ends in whitespace, so the user is completing the next word.
#endregion

namespace TimeWarp.Nuru;

[SuppressMessage
(
  "Performance",
  "CA1819:Properties should not return arrays",
  Justification = "Record type with array property is intentional for completion context"
)]
public record CompletionContext
(
  string[] Args,
  int CursorPosition,
  bool HasTrailingSpace = false
);
