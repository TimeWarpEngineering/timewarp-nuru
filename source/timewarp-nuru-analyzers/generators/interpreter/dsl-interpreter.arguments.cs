#region Purpose
// Invocation argument extraction helpers for the DSL interpreter.
#endregion

#region Design
// - ExtractStringArgumentAt prefers an argument whose name matches `parameterName` wherever it appears, so
//   reordered named arguments bind correctly (`.WithExample(description: "d", command: "c")`); it falls back
//   to the positional slot `index`.
// - Single-string callers (WithDescription, WithAlias, WithName) rely on the positional fallback to resolve a
//   lone named argument, which always sits at index 0.
// - ResolveArgumentAt returns the argument itself so callers can tell an absent argument from one that is
//   present but not a constant string (WithExample's command throws on the latter).
// - CreateDiagnosticFromException reports NURU_S999 as the fallback for throws not yet converted to specific
//   diagnostics.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  private static string? GetMethodName(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    return invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.Text,
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
      _ => null
    };
  }

  private string? ExtractStringArgument(InvocationExpressionSyntax invocationExpressionSyntax) =>
    ExtractStringArgumentAt(invocationExpressionSyntax, 0);

  private string? ExtractStringArgumentAt(InvocationExpressionSyntax invocationExpressionSyntax, int index, string? parameterName = null)
  {
    ArgumentSyntax? argumentSyntax = ResolveArgumentAt(invocationExpressionSyntax, index, parameterName);
    return argumentSyntax is null ? null : ExtractConstantString(argumentSyntax.Expression, GetMethodName(invocationExpressionSyntax));
  }

  private static ArgumentSyntax? ResolveArgumentAt(InvocationExpressionSyntax invocationExpressionSyntax, int index, string? parameterName = null)
  {
    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null)
      return null;

    if (parameterName is not null)
    {
      foreach (ArgumentSyntax candidateArgumentSyntax in argumentListSyntax.Arguments)
      {
        if (candidateArgumentSyntax.NameColon?.Name.Identifier.Text == parameterName)
          return candidateArgumentSyntax;
      }
    }

    return argumentListSyntax.Arguments.Count <= index ? null : argumentListSyntax.Arguments[index];
  }

  private string? ExtractConstantString(ExpressionSyntax expressionSyntax, string? methodName)
  {
    Optional<object?> constantOptional = SemanticModel.GetConstantValue(expressionSyntax, CancellationToken);
    if (!constantOptional.HasValue)
    {
      throw new InvalidOperationException(
        $"{methodName}() requires a compile-time constant string. Location: {expressionSyntax.GetLocation().GetLineSpan()}");
    }

    return constantOptional.Value as string;
  }

  private void ReportUnreadable(Microsoft.CodeAnalysis.SyntaxNode syntaxNode, string reason) =>
    CollectedDiagnostics.Add(Diagnostic.Create(
      DiagnosticDescriptors.UnreadableBuilderArgumentDiagnosticDescriptor, syntaxNode.GetLocation(), reason));

  private static Diagnostic CreateDiagnosticFromException(Exception exception, Location location)
  {
    DiagnosticDescriptor diagnosticDescriptor = new(
      id: "NURU_S999",
      title: "DSL Interpretation Error",
      messageFormat: "{0}",
      category: "TimeWarp.Nuru.Semantic",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "An error occurred while interpreting the DSL code.");

    return Diagnostic.Create(diagnosticDescriptor, location, exception.Message);
  }
}
