#region Purpose
// Escapes C# keywords as @-prefixed identifiers so generated code compiles with user-chosen names.
#endregion
#region Design
// EscapeIfKeyword prefixes @ for a reserved or contextual keyword. The @ applies to the whole
// following identifier, so __enumConverter_@type_0 is the token @type_0, not the name type with
// a suffix. Bare drops that @ before a prefix or suffix is added. A standalone
// local stays escaped.
// - EscapeIfKeyword is idempotent: it strips any existing leading @ before classifying, and uses Roslyn's
//   keyword tables rather than a hand-rolled set.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CSharpIdentifierUtils
{
  public static string BindingLocal(string name) => "__bound_" + Bare(name);

  public static string ConstructorLocal(string name) => "__dependency_" + Bare(name);

  public static string WithoutGlobalPrefix(string typeName) =>
    typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName[8..] : typeName;

  public static string TypeNameSuffix(string typeName)
  {
    StringBuilder suffixStringBuilder = new();
    foreach (char character in WithoutGlobalPrefix(typeName))
    {
      if (char.IsLetterOrDigit(character))
        suffixStringBuilder.Append(character);
      else
        suffixStringBuilder.Append('_').Append(((int)character).ToString("X4", global::System.Globalization.CultureInfo.InvariantCulture));
    }

    return suffixStringBuilder.ToString();
  }

  public static string EscapeIfKeyword(string identifier)
  {
    if (string.IsNullOrEmpty(identifier))
      return identifier;

    string name = identifier[0] == '@' ? identifier[1..] : identifier;
    if (name.Length == 0)
      return identifier;

    return IsKeyword(name) ? $"@{name}" : name;
  }

  public static string Bare(string identifier)
  {
    if (string.IsNullOrEmpty(identifier) || identifier[0] != '@')
      return identifier;

    return identifier[1..];
  }

  public static bool IsKeyword(string identifier)
  {
    if (string.IsNullOrEmpty(identifier))
      return false;

    string name = identifier[0] == '@' ? identifier[1..] : identifier;
    if (name.Length == 0)
      return false;

    return SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None
        || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None;
  }

  public static string ToCamelCase(string value)
  {
    if (string.IsNullOrEmpty(value))
      return value;

    string[] parts = value.Split('-');
    StringBuilder resultStringBuilder = new();

    for (int i = 0; i < parts.Length; i++)
    {
      string part = parts[i];
      if (string.IsNullOrEmpty(part))
        continue;

      if (i == 0)
      {
        resultStringBuilder.Append(char.ToLowerInvariant(part[0]));
      }
      else
      {
        resultStringBuilder.Append(char.ToUpperInvariant(part[0]));
      }

      if (part.Length > 1)
      {
        resultStringBuilder.Append(part[1..]);
      }
    }

    return resultStringBuilder.ToString();
  }
}
