#region Purpose
// Type and identifier validation methods for the parser (partial class).
#endregion

#region Design
// Parameter names and type constraints share the same identifier syntax. The analyzer resolves
// built-in and custom types after parsing.
#endregion

namespace TimeWarp.Nuru;

internal sealed partial class Parser
{
  private static bool IsValidIdentifierFormat(string identifier)
  {
    if (string.IsNullOrWhiteSpace(identifier))
    {
      return false;
    }

    char first = identifier[0];
    if (!char.IsLetter(first) && first != '_')
    {
      return false;
    }

    for (int i = 1; i < identifier.Length; i++)
    {
      char c = identifier[i];
      if (!char.IsLetterOrDigit(c) && c != '_')
      {
        return false;
      }
    }

    return true;
  }
}
