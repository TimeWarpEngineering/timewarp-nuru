#region Purpose
// Value-equatable source location for generator models, because Roslyn's Location is tied to a live SyntaxTree.
#endregion

#region Design
// - Roslyn's `Location` is tied to a live `SyntaxTree`, so carrying it in a model defeats value equality
//   (every edit makes a fresh tree) and re-runs the emit stage; this record keeps only the path and spans.
// - `ToLocation` binds to the matching syntax tree when a compilation is given so `#pragma warning` can
//   suppress the diagnostic; a path-only location has no `SourceTree` and pragmas do not apply.
// - `CreateFrom` returns null when the location has no source tree.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record LocationInfo(
  string FilePath,
  TextSpan TextSpan,
  LinePositionSpan LinePositionSpan)
{
  public Location ToLocation(Compilation? compilation = null)
  {
    if (compilation is not null)
    {
      foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
      {
        if (string.Equals(syntaxTree.FilePath, FilePath, StringComparison.Ordinal))
          return Location.Create(syntaxTree, TextSpan);
      }
    }

    return Location.Create(FilePath, TextSpan, LinePositionSpan);
  }

  public static LocationInfo? CreateFrom(Location? location)
  {
    if (location is null || location.SourceTree is null)
      return null;

    FileLinePositionSpan fileLinePositionSpan = location.GetLineSpan();
    return new LocationInfo(fileLinePositionSpan.Path, location.SourceSpan, fileLinePositionSpan.Span);
  }
}
