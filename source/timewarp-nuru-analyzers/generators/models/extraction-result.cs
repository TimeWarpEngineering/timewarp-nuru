#region Purpose
// Result of extracting an AppModel from source, carrying the model (if any) and diagnostics.
#endregion

#region Design
// - Errors are collected in `Diagnostics` rather than thrown, so the analyzer and generator share one error path.
// - Result states: model with no diagnostics is full success; model with diagnostics is partial success; no
//   model with diagnostics is failure; no model and no diagnostics indicates a bug (unlike
//   `EndpointExtractionResult`).
// - `Merge` keeps this model only when both results have a model (otherwise null) and concatenates the diagnostics.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ExtractionResult(
  AppModel? Model,
  ImmutableArray<Diagnostic> Diagnostics)
{
  public static ExtractionResult Success(AppModel model) =>
    new(model, []);

  public static ExtractionResult SuccessWithDiagnostics(AppModel model, ImmutableArray<Diagnostic> diagnostics) =>
    new(model, diagnostics);

  public static ExtractionResult Failure(Diagnostic diagnostic) =>
    new(null, [diagnostic]);

  public static ExtractionResult Failure(ImmutableArray<Diagnostic> diagnostics) =>
    new(null, diagnostics);

  public static ExtractionResult Empty => new(null, []);

  public bool IsSuccess => Model is not null;

  public bool HasDiagnostics => Diagnostics.Length > 0;

  public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);

  public ExtractionResult Merge(ExtractionResult other)
  {
    ArgumentNullException.ThrowIfNull(other);

    AppModel? mergedModel = Model is not null && other.Model is not null
      ? Model
      : null;

    ImmutableArray<Diagnostic> mergedDiagnostics = Diagnostics.AddRange(other.Diagnostics);

    return new ExtractionResult(mergedModel, mergedDiagnostics);
  }
}
