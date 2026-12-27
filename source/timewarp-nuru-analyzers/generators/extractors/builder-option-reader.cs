#region Purpose
// Read assignments that affect generated help, REPL and telemetry code.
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
  public IEnumerable<(string Name, ExpressionSyntax Value)> Assignments(
    ExpressionSyntax configureExpressionSyntax,
    Func<string, bool> allowed,
    bool ignoreRuntimeOptions = false)
  {
    if (configureExpressionSyntax is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      report(configureExpressionSyntax, "Use an inline lambda to configure generated options");
      return [];
    }

    return ReadLambda(lambdaExpressionSyntax, allowed, ReportUnsupported);

    void ReportUnsupported(CSharpSyntaxNode cSharpSyntaxNode)
    {
      if (!ignoreRuntimeOptions || cSharpSyntaxNode.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>()
          .Any(memberAccessExpressionSyntax => allowed(memberAccessExpressionSyntax.Name.Identifier.ValueText)))
      {
        report(cSharpSyntaxNode, "Use a direct option assignment in the configuration lambda");
      }
    }
  }

  internal static IEnumerable<(string Name, ExpressionSyntax Value)> ReadLambda(
    LambdaExpressionSyntax lambdaExpressionSyntax,
    Func<string, bool> allowed,
    Action<CSharpSyntaxNode>? unsupported = null)
  {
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
        string name = memberAccessExpressionSyntax.Name.Identifier.ValueText;
        if (allowed(name))
          yield return (name, assignmentExpressionSyntax.Right);
        else
          unsupported?.Invoke(assignmentExpressionSyntax.Right);
      }
      else if (expressionCSharpSyntaxNode is InvocationExpressionSyntax
               {
                 Expression: MemberAccessExpressionSyntax
                 {
                   Name.Identifier.ValueText: "Add",
                   Expression: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax receiverIdentifierNameSyntax } collectionMemberAccessExpressionSyntax
                 },
                 ArgumentList.Arguments.Count: 1
               } invocationExpressionSyntax && receiverIdentifierNameSyntax.Identifier.ValueText == parameter && allowed(collectionMemberAccessExpressionSyntax.Name.Identifier.ValueText + ".Add"))
      {
        yield return (collectionMemberAccessExpressionSyntax.Name.Identifier.ValueText + ".Add", invocationExpressionSyntax.ArgumentList.Arguments[0].Expression);
      }
      else
      {
        unsupported?.Invoke(expressionCSharpSyntaxNode);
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
