#region Purpose
// ReplConsoleReader partial for word case conversion and character transposition.
#endregion

#region Design
// Known limitation: cursor, word, transpose and delete math indexes UserInput by UTF-16 code unit,
// not grapheme cluster. Characters outside the BMP (emoji surrogate pairs) take two units, so a
// character-level edit between the halves can split the pair and leave a lone surrogate. ASCII and
// BMP text is unaffected. Full grapheme handling would touch every editing operation.
// Word characters are letters, digits and underscore. Upcase/Downcase/CapitalizeWord convert from
// the cursor to the end of the word and move the cursor there.
// SwapCharacters needs at least two characters; at the start it swaps the first two, at the end
// the two before the cursor, otherwise the cursor character with the previous one; the cursor then
// moves forward (Emacs behavior), never past the end.
// DeleteWord and BackwardDeleteWord are aliases of KillWord and BackwardKillWord (as in PSReadLine).
#endregion

namespace TimeWarp.Nuru;

public sealed partial class ReplConsoleReader
{
  internal Task HandleUpcaseWordAsync()
  {
    if (CursorPosition >= UserInput.Length)
      return Task.CompletedTask;

    SaveUndoState(isCharacterInput: false);

    int startPos = CursorPosition;
    int endPos = FindWordEnd(CursorPosition);

    if (endPos > startPos)
    {
      string beforeWord = UserInput[..startPos];
      string word = UserInput[startPos..endPos].ToUpperInvariant();
      string afterWord = UserInput[endPos..];

      UserInput = beforeWord + word + afterWord;
      CursorPosition = endPos;
    }

    ResetKillTracking();
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleDowncaseWordAsync()
  {
    if (CursorPosition >= UserInput.Length)
      return Task.CompletedTask;

    SaveUndoState(isCharacterInput: false);

    int startPos = CursorPosition;
    int endPos = FindWordEnd(CursorPosition);

    if (endPos > startPos)
    {
      string beforeWord = UserInput[..startPos];
      string word = UserInput[startPos..endPos].ToLowerInvariant();
      string afterWord = UserInput[endPos..];

      UserInput = beforeWord + word + afterWord;
      CursorPosition = endPos;
    }

    ResetKillTracking();
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleCapitalizeWordAsync()
  {
    if (CursorPosition >= UserInput.Length)
      return Task.CompletedTask;

    SaveUndoState(isCharacterInput: false);

    int startPos = CursorPosition;

    while (startPos < UserInput.Length && !IsWordChar(UserInput[startPos]))
      startPos++;

    if (startPos >= UserInput.Length)
      return Task.CompletedTask;

    int endPos = FindWordEnd(startPos);

    if (endPos > startPos)
    {
      string beforeWord = UserInput[..startPos];
      char firstChar = char.ToUpperInvariant(UserInput[startPos]);
      string restOfWord = UserInput[(startPos + 1)..endPos].ToLowerInvariant();
      string afterWord = UserInput[endPos..];

      UserInput = beforeWord + firstChar + restOfWord + afterWord;
      CursorPosition = endPos;
    }

    ResetKillTracking();
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleSwapCharactersAsync()
  {
    if (UserInput.Length < 2)
      return Task.CompletedTask;

    SaveUndoState(isCharacterInput: false);

    int swapPos;
    if (CursorPosition == 0)
    {
      swapPos = 0;
    }
    else if (CursorPosition >= UserInput.Length)
    {
      swapPos = CursorPosition - 2;
    }
    else
    {
      swapPos = CursorPosition - 1;
    }

    if (swapPos < 0 || swapPos + 1 >= UserInput.Length)
      return Task.CompletedTask;

    char[] chars = UserInput.ToCharArray();
    (chars[swapPos], chars[swapPos + 1]) = (chars[swapPos + 1], chars[swapPos]);
    UserInput = new string(chars);

    CursorPosition = Math.Min(swapPos + 2, UserInput.Length);

    ResetKillTracking();
    TabCompletionHandler.Reset();
    RedrawLine();
    return Task.CompletedTask;
  }

  internal Task HandleDeleteWordAsync()
  {
    return HandleKillWordAsync();
  }

  internal Task HandleBackwardDeleteWordAsync()
  {
    return HandleBackwardKillWordAsync();
  }

  private int FindWordEnd(int startPos)
  {
    int pos = startPos;

    if (pos < UserInput.Length && !IsWordChar(UserInput[pos]))
    {
      while (pos < UserInput.Length && !IsWordChar(UserInput[pos]))
        pos++;
    }

    while (pos < UserInput.Length && IsWordChar(UserInput[pos]))
      pos++;

    return pos;
  }
}
