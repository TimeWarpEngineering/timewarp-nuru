#region Purpose
// Source location of a RunAsync() call site, used to emit the [InterceptsLocation] attribute.
#endregion

#region Design
// - `AttributeSyntax` is the `[InterceptsLocation(version, data)]` source, precomputed at extraction from
//   `InterceptableLocation` and stored as a string. The model holds no live Roslyn objects (no
//   `InterceptableLocation` or `SyntaxTree`); a captured location defeats value equality and re-runs the emit
//   stage on every keystroke.
// - `FilePath`, `Line` and `Column` (1-based) are for diagnostics only.
// - `BuildInterceptSite.ReceiverTypeName` is the fully qualified (`global::`) type that declares the
//   intercepted `Build()`; it is declared on both `NuruAppBuilder` and `EndpointBuilder<TBuilder>`, so the
//   interceptor's `this` parameter type comes from the call's method symbol.
// - `InterceptSiteGroup` replaces an `ImmutableDictionary` (reference equality defeats caching);
//   `TryGetSites` mirrors `TryGetValue`.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record InterceptSiteModel(
  string AttributeSyntax,
  string FilePath,
  int Line,
  int Column)
{
  public override string ToString() => $"{FilePath}({Line},{Column})";

  public static InterceptSiteModel FromInterceptableLocation(InterceptableLocation interceptableLocation, Location location)
  {
    ArgumentNullException.ThrowIfNull(interceptableLocation);
    ArgumentNullException.ThrowIfNull(location);
    FileLinePositionSpan lineSpan = location.GetLineSpan();
    return new InterceptSiteModel(
      AttributeSyntax: interceptableLocation.GetInterceptsLocationAttributeSyntax(),
      FilePath: lineSpan.Path,
      Line: lineSpan.StartLinePosition.Line + 1,
      Column: lineSpan.StartLinePosition.Character + 1);
  }
}

public sealed record BuildInterceptSite(InterceptSiteModel Site, string ReceiverTypeName);

public sealed record InterceptSiteGroup(string MethodName, EquatableArray<InterceptSiteModel> Sites);

public static class InterceptSiteGroupExtensions
{
  public static bool TryGetSites(this EquatableArray<InterceptSiteGroup> groups, string methodName, out EquatableArray<InterceptSiteModel> sites)
  {
    foreach (InterceptSiteGroup group in groups)
    {
      if (group.MethodName == methodName)
      {
        sites = group.Sites;
        return true;
      }
    }

    sites = [];
    return false;
  }
}
