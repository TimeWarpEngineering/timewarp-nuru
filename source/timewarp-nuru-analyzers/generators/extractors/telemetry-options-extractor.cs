
namespace TimeWarp.Nuru.Generators;

#region Purpose
// Pull NuruTelemetryOptions assignments out of UseTelemetry lambdas into TelemetryModel.
#endregion

#region Design
// Values must be compile-time constants (a literal or a const), read through
// SemanticModel.GetConstantValue. The generated code carries them as literals, so nothing is
// resolved at run time (AOT and trim safe). Emitting a non-constant expression is not an option:
// it can name locals and members the generated code cannot reach.
// A value the extractor cannot read is skipped, but never in silence: an assignment to
// a known option, or an Add argument, that is not a constant reports NURU_T001 at the value, and a
// configure argument that is not a lambda reports NURU_T002. Statements of other shapes (an if,
// a local declaration) are still skipped without a diagnostic. ActivitySources / Meters ignore
// empty names and repeats.
// - Handled shapes: block and expression lambdas assigning options, and `options.ActivitySources.Add("name")`
//   / `options.Meters.Add("name")` with constant strings.
// - Extracted options: ServiceName, ServiceVersion, OtlpEndpoint (constant strings) and EnableTracing,
//   EnableMetrics, EnableLogging (bool).
#endregion

internal static class TelemetryOptionsExtractor
{
  public static TelemetryModel? Extract
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    ICollection<Diagnostic> diagnostics,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    if (configureExpressionSyntax is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.TelemetryConfigureNotLambdaDiagnosticDescriptor, configureExpressionSyntax.GetLocation()));
      return null;
    }

    TelemetryModel optionsTelemetryModel = TelemetryModel.DefaultTelemetryModel;
    foreach ((string propertyName, ExpressionSyntax valueExpressionSyntax) in BuilderOptionReader.ReadLambda(
      lambdaExpressionSyntax, static name => AssignmentFallback(name) is not null))
    {
      Optional<object?> constantOptional = semanticModel.GetConstantValue(valueExpressionSyntax, cancellationToken);
      if (!constantOptional.HasValue)
      {
        ReportNotConstant(diagnostics, valueExpressionSyntax, propertyName, AssignmentFallback(propertyName)!);
        continue;
      }

      optionsTelemetryModel = (propertyName, constantOptional.Value) switch
      {
        ("ServiceName", string name) => optionsTelemetryModel with { ServiceName = name },
        ("ServiceVersion", string version) => optionsTelemetryModel with { ServiceVersion = version },
        ("EnableTracing", bool tracing) => optionsTelemetryModel with { EnableTracing = tracing },
        ("EnableMetrics", bool metrics) => optionsTelemetryModel with { EnableMetrics = metrics },
        ("EnableLogging", bool logging) => optionsTelemetryModel with { EnableLogging = logging },
        ("OtlpEndpoint", string endpoint) => optionsTelemetryModel with { OtlpEndpoint = endpoint },
        ("ActivitySources.Add", string source) when !string.IsNullOrWhiteSpace(source) =>
          optionsTelemetryModel with { ActivitySourcesEquatableArray = AddDistinct(optionsTelemetryModel.ActivitySourcesEquatableArray, source) },
        ("Meters.Add", string meter) when !string.IsNullOrWhiteSpace(meter) =>
          optionsTelemetryModel with { MetersEquatableArray = AddDistinct(optionsTelemetryModel.MetersEquatableArray, meter) },
        _ => optionsTelemetryModel
      };
    }

    return optionsTelemetryModel;
  }

  private static string? AssignmentFallback(string? propertyName) => propertyName switch
  {
    "ActivitySources.Add" or "Meters.Add" => "The name is not added",
    "OtlpEndpoint" => "The app reads OTEL_EXPORTER_OTLP_ENDPOINT instead",
    "ServiceName" => "The default service name (OTEL_SERVICE_NAME, then the assembly name) applies",
    "ServiceVersion" => "The default service version (OTEL_SERVICE_VERSION, then the assembly version) applies",
    "EnableTracing" or "EnableMetrics" or "EnableLogging" => "The default (true) applies",
    _ => null
  };

  private static void ReportNotConstant
  (
    ICollection<Diagnostic> diagnostics,
    ExpressionSyntax valueExpressionSyntax,
    string optionName,
    string fallback
  ) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.TelemetryOptionNotConstantDiagnosticDescriptor, valueExpressionSyntax.GetLocation(), optionName, fallback));

  private static EquatableArray<string> AddDistinct(EquatableArray<string> namesEquatableArray, string name) =>
    namesEquatableArray.Contains(name, StringComparer.Ordinal) ? namesEquatableArray : namesEquatableArray.AddRange([name]);
}
