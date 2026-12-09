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
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    ReplModel optionsReplModel = ReplModel.DefaultReplModel;

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return ExtractFromLambda(lambdaExpressionSyntax, optionsReplModel, semanticModel, cancellationToken);
    }

    return null;
  }

  private static ReplModel ExtractFromLambda
  (
    LambdaExpressionSyntax lambdaExpressionSyntax,
    ReplModel baseOptionsReplModel,
    SemanticModel semanticModel,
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
      return baseOptionsReplModel;

    return lambdaExpressionSyntax.Body switch
    {
      BlockSyntax blockSyntax => ExtractFromBlock(blockSyntax, baseOptionsReplModel, parameterName),
      ExpressionSyntax expressionSyntax => ExtractFromExpression(expressionSyntax, baseOptionsReplModel, parameterName),
      _ => baseOptionsReplModel
    };
  }

  private static ReplModel ExtractFromBlock
  (
    BlockSyntax blockSyntax,
    ReplModel baseOptionsReplModel,
    string parameterName
  )
  {
    bool autoStartWhenEmpty = baseOptionsReplModel.AutoStartWhenEmpty;

    foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
    {
      if (statementSyntax is not ExpressionStatementSyntax expressionStatementSyntax)
        continue;

      if (expressionStatementSyntax.Expression is not AssignmentExpressionSyntax assignmentExpressionSyntax)
        continue;

      if (!IsParameterPropertyAssignment(assignmentExpressionSyntax.Left, parameterName, out string? propertyName))
        continue;

      object? value = ExtractConstantValue(assignmentExpressionSyntax.Right);
      if (value is null)
        continue;

      switch (propertyName)
      {
        case "AutoStartWhenEmpty" when value is bool boolValue:
          autoStartWhenEmpty = boolValue;
          break;
      }
    }

    return baseOptionsReplModel with
    {
      AutoStartWhenEmpty = autoStartWhenEmpty
    };
  }

  private static ReplModel ExtractFromExpression
  (
    ExpressionSyntax expressionSyntax,
    ReplModel baseOptionsReplModel,
    string parameterName
  )
  {
    bool autoStartWhenEmpty = baseOptionsReplModel.AutoStartWhenEmpty;

    if (expressionSyntax is AssignmentExpressionSyntax assignmentExpressionSyntax)
    {
      if (IsParameterPropertyAssignment(assignmentExpressionSyntax.Left, parameterName, out string? propertyName))
      {
        object? value = ExtractConstantValue(assignmentExpressionSyntax.Right);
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

    return baseOptionsReplModel with
    {
      AutoStartWhenEmpty = autoStartWhenEmpty
    };
  }

  private static bool IsParameterPropertyAssignment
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

  private static object? ExtractConstantValue(ExpressionSyntax expressionSyntax)
  {
    return expressionSyntax switch
    {
      LiteralExpressionSyntax literalExpressionSyntax => literalExpressionSyntax.Token.Value,
      _ => null
    };
  }
}
