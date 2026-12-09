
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

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return ExtractFromLambda(lambdaExpressionSyntax, TelemetryModel.DefaultTelemetryModel, semanticModel, diagnostics, cancellationToken);
    }

    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.TelemetryConfigureNotLambdaDiagnosticDescriptor, configureExpressionSyntax.GetLocation()));
    return null;
  }

  private static TelemetryModel ExtractFromLambda
  (
    LambdaExpressionSyntax lambdaExpressionSyntax,
    TelemetryModel baseOptionsTelemetryModel,
    SemanticModel semanticModel,
    ICollection<Diagnostic> diagnostics,
    CancellationToken cancellationToken
  )
  {
    string? parameterName = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.Text,
      ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax when parenthesizedLambdaExpressionSyntax.ParameterList.Parameters.Count > 0
        => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.Text,
      _ => null
    };

    if (parameterName is null)
      return baseOptionsTelemetryModel;

    TelemetryModel optionsTelemetryModel = baseOptionsTelemetryModel;
    switch (lambdaExpressionSyntax.Body)
    {
      case BlockSyntax blockSyntax:
        foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
        {
          if (statementSyntax is ExpressionStatementSyntax expressionStatementSyntax)
            optionsTelemetryModel = Apply(expressionStatementSyntax.Expression, optionsTelemetryModel, parameterName, semanticModel, diagnostics, cancellationToken);
        }

        break;
      case ExpressionSyntax expressionSyntax:
        optionsTelemetryModel = Apply(expressionSyntax, optionsTelemetryModel, parameterName, semanticModel, diagnostics, cancellationToken);
        break;
    }

    return optionsTelemetryModel;
  }

  private static TelemetryModel Apply
  (
    ExpressionSyntax expressionSyntax,
    TelemetryModel optionsTelemetryModel,
    string parameterName,
    SemanticModel semanticModel,
    ICollection<Diagnostic> diagnostics,
    CancellationToken cancellationToken
  )
  {
    return expressionSyntax switch
    {
      AssignmentExpressionSyntax assignmentExpressionSyntax
        => ApplyAssignment(assignmentExpressionSyntax, optionsTelemetryModel, parameterName, semanticModel, diagnostics, cancellationToken),
      InvocationExpressionSyntax invocationExpressionSyntax
        => ApplyAdd(invocationExpressionSyntax, optionsTelemetryModel, parameterName, semanticModel, diagnostics, cancellationToken),
      _ => optionsTelemetryModel
    };
  }

  private static TelemetryModel ApplyAssignment
  (
    AssignmentExpressionSyntax assignmentExpressionSyntax,
    TelemetryModel optionsTelemetryModel,
    string parameterName,
    SemanticModel semanticModel,
    ICollection<Diagnostic> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (!IsParameterProperty(assignmentExpressionSyntax.Left, parameterName, out string? propertyName))
      return optionsTelemetryModel;

    string? fallback = AssignmentFallback(propertyName);
    if (fallback is null)
      return optionsTelemetryModel;

    Optional<object?> constantOptional = semanticModel.GetConstantValue(assignmentExpressionSyntax.Right, cancellationToken);
    if (!constantOptional.HasValue)
    {
      ReportNotConstant(diagnostics, assignmentExpressionSyntax.Right, propertyName!, fallback);
      return optionsTelemetryModel;
    }

    return (propertyName, constantOptional.Value) switch
    {
      ("ServiceName", string name) => optionsTelemetryModel with { ServiceName = name },
      ("ServiceVersion", string version) => optionsTelemetryModel with { ServiceVersion = version },
      ("EnableTracing", bool tracing) => optionsTelemetryModel with { EnableTracing = tracing },
      ("EnableMetrics", bool metrics) => optionsTelemetryModel with { EnableMetrics = metrics },
      ("EnableLogging", bool logging) => optionsTelemetryModel with { EnableLogging = logging },
      ("OtlpEndpoint", string endpoint) => optionsTelemetryModel with { OtlpEndpoint = endpoint },
      _ => optionsTelemetryModel
    };
  }

  private static string? AssignmentFallback(string? propertyName) => propertyName switch
  {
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

  private static TelemetryModel ApplyAdd
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    TelemetryModel optionsTelemetryModel,
    string parameterName,
    SemanticModel semanticModel,
    ICollection<Diagnostic> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax { Name.Identifier.Text: "Add" } addMemberAccessExpressionSyntax)
      return optionsTelemetryModel;

    if (!IsParameterProperty(addMemberAccessExpressionSyntax.Expression, parameterName, out string? propertyName))
      return optionsTelemetryModel;

    if (propertyName is not ("ActivitySources" or "Meters"))
      return optionsTelemetryModel;

    if (invocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
      return optionsTelemetryModel;

    ExpressionSyntax argumentExpressionSyntax = invocationExpressionSyntax.ArgumentList.Arguments[0].Expression;
    Optional<object?> constantOptional = semanticModel.GetConstantValue(argumentExpressionSyntax, cancellationToken);
    if (!constantOptional.HasValue)
    {
      ReportNotConstant(diagnostics, argumentExpressionSyntax, $"{propertyName}.Add", "The name is not added");
      return optionsTelemetryModel;
    }

    if (constantOptional.Value is not string name || string.IsNullOrWhiteSpace(name))
      return optionsTelemetryModel;

    return propertyName switch
    {
      "ActivitySources" => optionsTelemetryModel with { ActivitySourcesEquatableArray = AddDistinct(optionsTelemetryModel.ActivitySourcesEquatableArray, name) },
      "Meters" => optionsTelemetryModel with { MetersEquatableArray = AddDistinct(optionsTelemetryModel.MetersEquatableArray, name) },
      _ => optionsTelemetryModel
    };
  }

  private static EquatableArray<string> AddDistinct(EquatableArray<string> namesEquatableArray, string name) =>
    namesEquatableArray.Contains(name, StringComparer.Ordinal) ? namesEquatableArray : namesEquatableArray.AddRange([name]);

  private static bool IsParameterProperty
  (
    ExpressionSyntax expressionSyntax,
    string parameterName,
    out string? propertyName
  )
  {
    propertyName = null;

    if (expressionSyntax is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return false;

    if (memberAccessExpressionSyntax.Expression is not IdentifierNameSyntax identifierNameSyntax)
      return false;

    if (identifierNameSyntax.Identifier.Text != parameterName)
      return false;

    propertyName = memberAccessExpressionSyntax.Name.Identifier.Text;
    return true;
  }
}
