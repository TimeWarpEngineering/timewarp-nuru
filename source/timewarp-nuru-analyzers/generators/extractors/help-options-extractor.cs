
namespace TimeWarp.Nuru.Generators;

#region Purpose
// Pull HelpOptions assignments out of ConfigureHelp lambdas into HelpModel.
#endregion

#region Design
// - Handles `.ConfigureHelp(options => { options.X = true; })` block lambdas and `.ConfigureHelp(options =>
//   options.X = true)` expression lambdas.
// - Extracts ShowPerCommandHelpRoutes, ShowReplCommandsInCli, ShowCompletionRoutes (bool) and ExcludePatterns
//   (string literals).
#endregion

internal static class HelpOptionsExtractor
{
  public static HelpModel? Extract
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    _ = semanticModel;
    _ = cancellationToken;

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    HelpModel optionsHelpModel = HelpModel.DefaultHelpModel;

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return ExtractFromLambda(lambdaExpressionSyntax, optionsHelpModel);
    }

    return null;
  }

  private static HelpModel ExtractFromLambda
  (
    LambdaExpressionSyntax lambdaExpressionSyntax,
    HelpModel baseOptionsHelpModel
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
      return baseOptionsHelpModel;

    return lambdaExpressionSyntax.Body switch
    {
      BlockSyntax blockSyntax => ExtractFromStatements(blockSyntax.Statements, baseOptionsHelpModel, parameterName),
      ExpressionSyntax expressionSyntax => ExtractFromExpression(expressionSyntax, baseOptionsHelpModel, parameterName),
      _ => baseOptionsHelpModel
    };
  }

  private static HelpModel ExtractFromStatements
  (
    SyntaxList<StatementSyntax> statementsSyntaxList,
    HelpModel baseOptionsHelpModel,
    string parameterName
  )
  {
    bool showPerCommandHelpRoutes = baseOptionsHelpModel.ShowPerCommandHelpRoutes;
    bool showReplCommandsInCli = baseOptionsHelpModel.ShowReplCommandsInCli;
    bool showCompletionRoutes = baseOptionsHelpModel.ShowCompletionRoutes;
    EquatableArray<string> excludePatternsEquatableArray = baseOptionsHelpModel.ExcludePatternsEquatableArray;

    foreach (StatementSyntax statementSyntax in statementsSyntaxList)
    {
      if (statementSyntax is not ExpressionStatementSyntax expressionStatementSyntax)
        continue;

      if (expressionStatementSyntax.Expression is not AssignmentExpressionSyntax assignmentExpressionSyntax)
        continue;

      ApplyAssignment(
        assignmentExpressionSyntax,
        parameterName,
        ref showPerCommandHelpRoutes,
        ref showReplCommandsInCli,
        ref showCompletionRoutes,
        ref excludePatternsEquatableArray);
    }

    return baseOptionsHelpModel with
    {
      ShowPerCommandHelpRoutes = showPerCommandHelpRoutes,
      ShowReplCommandsInCli = showReplCommandsInCli,
      ShowCompletionRoutes = showCompletionRoutes,
      ExcludePatternsEquatableArray = excludePatternsEquatableArray
    };
  }

  private static HelpModel ExtractFromExpression
  (
    ExpressionSyntax expressionSyntax,
    HelpModel baseOptionsHelpModel,
    string parameterName
  )
  {
    bool showPerCommandHelpRoutes = baseOptionsHelpModel.ShowPerCommandHelpRoutes;
    bool showReplCommandsInCli = baseOptionsHelpModel.ShowReplCommandsInCli;
    bool showCompletionRoutes = baseOptionsHelpModel.ShowCompletionRoutes;
    EquatableArray<string> excludePatternsEquatableArray = baseOptionsHelpModel.ExcludePatternsEquatableArray;

    if (expressionSyntax is AssignmentExpressionSyntax assignmentExpressionSyntax)
    {
      ApplyAssignment(
        assignmentExpressionSyntax,
        parameterName,
        ref showPerCommandHelpRoutes,
        ref showReplCommandsInCli,
        ref showCompletionRoutes,
        ref excludePatternsEquatableArray);
    }

    return baseOptionsHelpModel with
    {
      ShowPerCommandHelpRoutes = showPerCommandHelpRoutes,
      ShowReplCommandsInCli = showReplCommandsInCli,
      ShowCompletionRoutes = showCompletionRoutes,
      ExcludePatternsEquatableArray = excludePatternsEquatableArray
    };
  }

  private static void ApplyAssignment
  (
    AssignmentExpressionSyntax assignmentExpressionSyntax,
    string parameterName,
    ref bool showPerCommandHelpRoutes,
    ref bool showReplCommandsInCli,
    ref bool showCompletionRoutes,
    ref EquatableArray<string> excludePatternsEquatableArray
  )
  {
    if (!IsParameterPropertyAssignment(assignmentExpressionSyntax.Left, parameterName, out string? propertyName))
      return;

    switch (propertyName)
    {
      case "ShowPerCommandHelpRoutes" when ExtractBool(assignmentExpressionSyntax.Right) is bool boolValue:
        showPerCommandHelpRoutes = boolValue;
        break;
      case "ShowReplCommandsInCli" when ExtractBool(assignmentExpressionSyntax.Right) is bool boolValue:
        showReplCommandsInCli = boolValue;
        break;
      case "ShowCompletionRoutes" when ExtractBool(assignmentExpressionSyntax.Right) is bool boolValue:
        showCompletionRoutes = boolValue;
        break;
      case "ExcludePatterns":
        EquatableArray<string>? patternsEquatableArray = ExtractStringCollection(assignmentExpressionSyntax.Right);
        if (patternsEquatableArray is not null)
        {
          excludePatternsEquatableArray = patternsEquatableArray.Value;
        }

        break;
    }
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

  private static bool? ExtractBool(ExpressionSyntax expressionSyntax)
  {
    return expressionSyntax is LiteralExpressionSyntax literalExpressionSyntax && literalExpressionSyntax.Token.Value is bool boolValue
      ? boolValue
      : null;
  }

  private static EquatableArray<string>? ExtractStringCollection(ExpressionSyntax expressionSyntax)
  {
    List<string> patterns = [];

    switch (expressionSyntax)
    {
      case CollectionExpressionSyntax collectionExpressionSyntax:
        foreach (CollectionElementSyntax collectionElementSyntax in collectionExpressionSyntax.Elements)
        {
          if (collectionElementSyntax is ExpressionElementSyntax expressionElementSyntax
            && TryExtractString(expressionElementSyntax.Expression, out string collectionValue))
          {
            patterns.Add(collectionValue);
          }
        }

        break;

      case ImplicitArrayCreationExpressionSyntax implicitArrayCreationExpressionSyntax when implicitArrayCreationExpressionSyntax.Initializer is not null:
        AddFromInitializer(implicitArrayCreationExpressionSyntax.Initializer, patterns);
        break;

      case ArrayCreationExpressionSyntax arrayCreationExpressionSyntax when arrayCreationExpressionSyntax.Initializer is not null:
        AddFromInitializer(arrayCreationExpressionSyntax.Initializer, patterns);
        break;

      case ObjectCreationExpressionSyntax objectCreationExpressionSyntax when objectCreationExpressionSyntax.Initializer is not null:
        AddFromInitializer(objectCreationExpressionSyntax.Initializer, patterns);
        break;

      default:
        return null;
    }

    return [.. patterns];
  }

  private static void AddFromInitializer(InitializerExpressionSyntax initializerExpressionSyntax, List<string> patterns)
  {
    foreach (ExpressionSyntax expressionSyntax in initializerExpressionSyntax.Expressions)
    {
      if (TryExtractString(expressionSyntax, out string value))
      {
        patterns.Add(value);
      }
    }
  }

  private static bool TryExtractString(ExpressionSyntax expressionSyntax, out string value)
  {
    if (expressionSyntax is LiteralExpressionSyntax literalExpressionSyntax && literalExpressionSyntax.Token.Value is string stringValue)
    {
      value = stringValue;
      return true;
    }

    value = "";
    return false;
  }
}
