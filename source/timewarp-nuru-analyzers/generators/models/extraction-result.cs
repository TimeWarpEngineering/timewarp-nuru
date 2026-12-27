#region Purpose
// Result of extracting an AppModel from source, carrying the model (if any) and diagnostics.
#endregion

#region Design
// - Errors are collected in `Diagnostics` rather than thrown, so the analyzer and generator share one error path.
// - Result states: model with no diagnostics is full success; model with diagnostics is partial success; no
//   model with diagnostics is failure; no model and no diagnostics indicates a bug (unlike
//   `EndpointExtractionResult`).
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ExtractionResult(
  AppModel? AppModel,
  ImmutableArray<Diagnostic> Diagnostics)
{
  public static ExtractionResult Success(AppModel appModel) =>
    new(appModel, []);

  public static ExtractionResult SuccessWithDiagnostics(AppModel appModel, ImmutableArray<Diagnostic> diagnostics) =>
    new(appModel, diagnostics);

  public static ExtractionResult Failure(Diagnostic diagnostic) =>
    new(null, [diagnostic]);

  public static ExtractionResult Failure(ImmutableArray<Diagnostic> diagnostics) =>
    new(null, diagnostics);

  public static ExtractionResult EmptyExtractionResult => new(null, []);

  public bool IsSuccess => AppModel is not null;

  public bool HasDiagnostics => Diagnostics.Length > 0;

  public bool HasErrors => Diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
}
