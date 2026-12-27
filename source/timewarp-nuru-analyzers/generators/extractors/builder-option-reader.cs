#region Purpose
// Read assignments that affect generated help and REPL code.
#endregion

#region Design
// Only AutoStartWhenEmpty is compiled into the REPL entry point. Other REPL options
// are applied by the runtime delegate and need not be constants.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed class BuilderOptionReader(
  SemanticModel semanticModel,
  Action<Microsoft.CodeAnalysis.SyntaxNode, string> report,
  CancellationToken cancellationToken)
{
  public IEnumerable<(string Name, ExpressionSyntax Value)> Assignments(ExpressionSyntax configureExpressionSyntax, bool repl)
  {
    if (configureExpressionSyntax is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      report(configureExpressionSyntax, "Use an inline lambda to configure generated options");
      yield break;
    }

    string? parameter = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters.FirstOrDefault()?.Identifier.ValueText,
      _ => null
    };

    IEnumerable<CSharpSyntaxNode> statements = lambdaExpressionSyntax.Body is BlockSyntax blockSyntax ? blockSyntax.Statements : [lambdaExpressionSyntax.Body];
    foreach (CSharpSyntaxNode statementCSharpSyntaxNode in statements)
    {
      CSharpSyntaxNode expressionCSharpSyntaxNode = statementCSharpSyntaxNode is ExpressionStatementSyntax expressionStatementSyntax ? expressionStatementSyntax.Expression : statementCSharpSyntaxNode;
      if (expressionCSharpSyntaxNode is AssignmentExpressionSyntax
          {
            Left: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax identifierNameSyntax } memberAccessExpressionSyntax
          } assignmentExpressionSyntax && identifierNameSyntax.Identifier.ValueText == parameter && assignmentExpressionSyntax.IsKind(SyntaxKind.SimpleAssignmentExpression))
      {
        yield return (memberAccessExpressionSyntax.Name.Identifier.ValueText, assignmentExpressionSyntax.Right);
      }
      else if (!repl || expressionCSharpSyntaxNode.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>()
        .Any(memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText == "AutoStartWhenEmpty"))
      {
        report(expressionCSharpSyntaxNode, "Use a direct option assignment in the configuration lambda");
      }
    }
  }

  public T Constant<T>(ExpressionSyntax expressionSyntax, T fallback)
  {
    Optional<object?> constantOptional = semanticModel.GetConstantValue(expressionSyntax, cancellationToken);
    if (constantOptional.HasValue && constantOptional.Value is T constant)
      return constant;

    report(expressionSyntax, "Expected a compile-time constant option value");
    return fallback;
  }

  public void Unsupported(Microsoft.CodeAnalysis.SyntaxNode syntaxNode) =>
    report(syntaxNode, "Unsupported help option or collection. Use a direct assignment with constant values");
}
