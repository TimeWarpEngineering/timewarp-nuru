#region Purpose
// Type and identifier validation methods for the parser (partial class).
#endregion

#region Design
// A type constraint is accepted if it is a built-in name or any valid identifier, since custom type
// converters can be registered. Identifier format: first character a letter or underscore, the rest
// letters, digits or underscores.
#endregion

namespace TimeWarp.Nuru;

internal sealed partial class Parser
{
  private static bool IsBuiltInType(string type)
  {
    return BuiltInTypeNames.Contains(type);
  }

  private static bool IsValidTypeConstraint(string type)
  {
    if (IsBuiltInType(type)) return true;

    return IsValidIdentifierFormat(type);
  }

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
