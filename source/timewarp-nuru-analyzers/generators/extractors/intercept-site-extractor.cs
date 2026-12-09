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
  public static InterceptSiteModel? Extract(SemanticModel semanticModel, InvocationExpressionSyntax invocationExpressionSyntax)
  {
    InterceptableLocation? interceptableLocation = semanticModel.GetInterceptableLocation(invocationExpressionSyntax);

    if (interceptableLocation is null)
      return null;

    Location? location = GetMethodNameLocation(invocationExpressionSyntax);
    if (location is null)
      return null;

    return InterceptSiteModel.FromInterceptableLocation(interceptableLocation, location);
  }

  public static InterceptSiteModel? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    return Extract(generatorSyntaxContext.SemanticModel, invocationExpressionSyntax);
  }

  private static Location? GetMethodNameLocation(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    return invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.GetLocation(),

      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.GetLocation(),

      MemberBindingExpressionSyntax memberBindingExpressionSyntax => memberBindingExpressionSyntax.Name.GetLocation(),

      _ => invocationExpressionSyntax.Expression.GetLocation()
    };
  }

  public static bool IsValid(InterceptSiteModel interceptSiteModel)
  {
    if (string.IsNullOrEmpty(interceptSiteModel.FilePath))
      return false;

    if (interceptSiteModel.Line < 1)
      return false;

    if (interceptSiteModel.Column < 1)
      return false;

    return true;
  }

  public static string FormatForDiagnostic(InterceptSiteModel interceptSiteModel)
  {
    string fileName = Path.GetFileName(interceptSiteModel.FilePath);
    return $"{fileName}({interceptSiteModel.Line},{interceptSiteModel.Column})";
  }
}
