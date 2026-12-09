#region Purpose
// Extracts the InterceptableLocation data used to emit [InterceptsLocation] attributes for intercepted calls.
#endregion

#region Design
// In .NET 10 / C# 14, interceptors use the new InterceptableLocation API
// which provides a versioned, opaque data encoding. This is more portable
// across machines and more evolvable than the old file/line/column approach.
//
// See: https://github.com/dotnet/roslyn/issues/72133
// - GetInterceptableLocation returns null when a call cannot be intercepted; callers must handle that.
// - The human-readable file/line/column location is for diagnostics only; the emitted attribute uses the
//   opaque versioned data.
// - The diagnostic location is the method name (RunAsync) for `app.RunAsync()`, `RunAsync()` and
//   `app?.RunAsync()`.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class InterceptSiteExtractor
{
  public static InterceptSiteModel? Extract(SemanticModel semanticModel, InvocationExpressionSyntax invocation)
  {
    InterceptableLocation? interceptableLocation = semanticModel.GetInterceptableLocation(invocation);

    if (interceptableLocation is null)
      return null;

    Location? location = GetMethodNameLocation(invocation);
    if (location is null)
      return null;

    return InterceptSiteModel.FromInterceptableLocation(interceptableLocation, location);
  }

  public static InterceptSiteModel? Extract
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax invocation)
      return null;

    return Extract(context.SemanticModel, invocation);
  }

  private static Location? GetMethodNameLocation(InvocationExpressionSyntax invocation)
  {
    return invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name.GetLocation(),

      IdentifierNameSyntax identifier => identifier.GetLocation(),

      MemberBindingExpressionSyntax memberBinding => memberBinding.Name.GetLocation(),

      _ => invocation.Expression.GetLocation()
    };
  }

  public static bool IsValid(InterceptSiteModel site)
  {
    if (string.IsNullOrEmpty(site.FilePath))
      return false;

    if (site.Line < 1)
      return false;

    if (site.Column < 1)
      return false;

    return true;
  }

  public static string FormatForDiagnostic(InterceptSiteModel site)
  {
    string fileName = Path.GetFileName(site.FilePath);
    return $"{fileName}({site.Line},{site.Column})";
  }
}
