#region Purpose
// Contract for parsing route patterns into abstract syntax trees.
#endregion

#region Design
// Parse returns a ParseResult carrying either the tree or the errors; it reports problems rather than
// throwing, so callers can show every error at once.
#endregion

namespace TimeWarp.Nuru;

internal interface IParser
{
  ParseResult<Syntax> Parse(string pattern);
}
