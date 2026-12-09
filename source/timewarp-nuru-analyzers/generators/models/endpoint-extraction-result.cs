#region Purpose
// Result of extracting a RouteDefinition from a [NuruRoute] endpoint class, with any diagnostics.
#endregion

#region Design
// - Result states: route and no diagnostics is full success; route with diagnostics is partial success
//   (warnings or non-fatal errors); no route with diagnostics is failure; no route and no diagnostics means
//   there was nothing to extract (e.g. missing Handler class).
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record EndpointExtractionResult(
  RouteDefinition? Route,
  ImmutableArray<Diagnostic> Diagnostics)
{
  public static EndpointExtractionResult Success(RouteDefinition route) =>
    new(route, []);

  public static EndpointExtractionResult SuccessWithDiagnostics(RouteDefinition route, ImmutableArray<Diagnostic> diagnostics) =>
    new(route, diagnostics);

  public static EndpointExtractionResult Failure(Diagnostic diagnostic) =>
    new(null, [diagnostic]);

  public static EndpointExtractionResult Failure(ImmutableArray<Diagnostic> diagnostics) =>
    new(null, diagnostics);

  public static EndpointExtractionResult Empty => new(null, []);

  public bool IsSuccess => Route is not null;

  public bool HasDiagnostics => Diagnostics.Length > 0;

  public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}
