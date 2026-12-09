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
//   present but not a string literal (WithExample's command throws on the latter).
// - CreateDiagnosticFromException reports NURU_S999 as the fallback for throws not yet converted to specific
//   diagnostics.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  private static string? GetMethodName(InvocationExpressionSyntax invocation)
  {
    return invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.Text,
      IdentifierNameSyntax identifier => identifier.Identifier.Text,
      _ => null
    };
  }

  private static string? ExtractStringArgument(InvocationExpressionSyntax invocation) =>
    ExtractStringArgumentAt(invocation, 0);

  private static string? ExtractStringArgumentAt(InvocationExpressionSyntax invocation, int index, string? parameterName = null)
  {
    ArgumentSyntax? argument = ResolveArgumentAt(invocation, index, parameterName);
    return argument is null ? null : ExtractLiteralStringValue(argument.Expression);
  }

  private static ArgumentSyntax? ResolveArgumentAt(InvocationExpressionSyntax invocation, int index, string? parameterName = null)
  {
    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args is null)
      return null;

    if (parameterName is not null)
    {
      foreach (ArgumentSyntax candidate in args.Arguments)
      {
        if (candidate.NameColon?.Name.Identifier.Text == parameterName)
          return candidate;
      }
    }

    return args.Arguments.Count <= index ? null : args.Arguments[index];
  }

  private static string? ExtractLiteralStringValue(ExpressionSyntax expression) =>
    expression switch
    {
      LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression)
        => literal.Token.ValueText,
      _ => null
    };

  private static Diagnostic CreateDiagnosticFromException(Exception exception, Location location)
  {
    DiagnosticDescriptor descriptor = new(
      id: "NURU_S999",
      title: "DSL Interpretation Error",
      messageFormat: "{0}",
      category: "TimeWarp.Nuru.Semantic",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "An error occurred while interpreting the DSL code.");

    return Diagnostic.Create(descriptor, location, exception.Message);
  }
}
