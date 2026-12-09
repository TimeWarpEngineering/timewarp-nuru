#region Purpose
// Extracts ReplOptions configuration from AddRepl() lambda expressions.
#endregion

#region Design
// Handles:
// - .AddRepl(options => { options.AutoStartWhenEmpty = true; })  - inline lambda with block
// - .AddRepl(options => options.AutoStartWhenEmpty = true)       - inline lambda with expression
//
// Extracts:
// - AutoStartWhenEmpty (bool)
// - Starts from defaults and applies only assignments to a property of the lambda parameter (any parameter
//   name works, e.g. "options" or "o"); only constant true/false values are supported.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReplOptionsExtractor
{
  public static ReplModel? Extract
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpression = args.Arguments[0].Expression;

    ReplModel options = ReplModel.Default;

    if (configureExpression is LambdaExpressionSyntax lambda)
    {
      return ExtractFromLambda(lambda, options, semanticModel, cancellationToken);
    }

    return null;
  }

  private static ReplModel ExtractFromLambda
  (
    LambdaExpressionSyntax lambda,
    ReplModel baseOptions,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    string? parameterName = lambda switch
    {
      SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.Text,
      ParenthesizedLambdaExpressionSyntax paren when paren.ParameterList.Parameters.Count > 0
        => paren.ParameterList.Parameters[0].Identifier.Text,
      _ => null
    };

    if (parameterName is null)
      return baseOptions;

    return lambda.Body switch
    {
      BlockSyntax block => ExtractFromBlock(block, baseOptions, parameterName),
      ExpressionSyntax expression => ExtractFromExpression(expression, baseOptions, parameterName),
      _ => baseOptions
    };
  }

  private static ReplModel ExtractFromBlock
  (
    BlockSyntax block,
    ReplModel baseOptions,
    string parameterName
  )
  {
    bool autoStartWhenEmpty = baseOptions.AutoStartWhenEmpty;

    foreach (StatementSyntax statement in block.Statements)
    {
      if (statement is not ExpressionStatementSyntax exprStmt)
        continue;

      if (exprStmt.Expression is not AssignmentExpressionSyntax assignment)
        continue;

      if (!IsParameterPropertyAssignment(assignment.Left, parameterName, out string? propertyName))
        continue;

      object? value = ExtractConstantValue(assignment.Right);
      if (value is null)
        continue;

      switch (propertyName)
      {
        case "AutoStartWhenEmpty" when value is bool boolValue:
          autoStartWhenEmpty = boolValue;
          break;
      }
    }

    return baseOptions with
    {
      AutoStartWhenEmpty = autoStartWhenEmpty
    };
  }

  private static ReplModel ExtractFromExpression
  (
    ExpressionSyntax expression,
    ReplModel baseOptions,
    string parameterName
  )
  {
    bool autoStartWhenEmpty = baseOptions.AutoStartWhenEmpty;

    if (expression is AssignmentExpressionSyntax assignment)
    {
      if (IsParameterPropertyAssignment(assignment.Left, parameterName, out string? propertyName))
      {
        object? value = ExtractConstantValue(assignment.Right);
        if (value is not null)
        {
          switch (propertyName)
          {
            case "AutoStartWhenEmpty" when value is bool boolValue:
              autoStartWhenEmpty = boolValue;
              break;
          }
        }
      }
    }

    return baseOptions with
    {
      AutoStartWhenEmpty = autoStartWhenEmpty
    };
  }

  private static bool IsParameterPropertyAssignment
  (
    ExpressionSyntax expression,
    string parameterName,
    out string? propertyName
  )
  {
    propertyName = null;

    if (expression is not MemberAccessExpressionSyntax memberAccess)
      return false;

    if (memberAccess.Expression is not IdentifierNameSyntax identifier)
      return false;

    if (identifier.Identifier.Text != parameterName)
      return false;

    propertyName = memberAccess.Name.Identifier.Text;
    return true;
  }

  private static object? ExtractConstantValue(ExpressionSyntax expression)
  {
    return expression switch
    {
      LiteralExpressionSyntax literal => literal.Token.Value,
      _ => null
    };
  }
}
