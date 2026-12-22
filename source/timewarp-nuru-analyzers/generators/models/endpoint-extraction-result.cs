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
  RouteDefinition? RouteDefinition,
  ImmutableArray<Diagnostic> Diagnostics)
{
  public static EndpointExtractionResult Success(RouteDefinition routeDefinition) =>
    new(routeDefinition, []);

  public static EndpointExtractionResult SuccessWithDiagnostics(RouteDefinition routeDefinition, ImmutableArray<Diagnostic> diagnostics) =>
    new(routeDefinition, diagnostics);

  public static EndpointExtractionResult Failure(Diagnostic diagnostic) =>
    new(null, [diagnostic]);

  public static EndpointExtractionResult Failure(ImmutableArray<Diagnostic> diagnostics) =>
    new(null, diagnostics);

  public static EndpointExtractionResult EmptyEndpointExtractionResult => new(null, []);

  public bool IsSuccess => RouteDefinition is not null;

  public bool HasDiagnostics => Diagnostics.Length > 0;

  public bool HasErrors => Diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
}
