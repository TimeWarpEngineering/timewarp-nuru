#region Purpose
// Read compile-time ConfigureHelp filters, including each individual exclusion pattern.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class HelpOptionsExtractor
{
  public static HelpModel Extract(ExpressionSyntax configureExpressionSyntax, BuilderOptionReader builderOptionReader)
  {
    HelpModel helpModel = HelpModel.DefaultHelpModel;
    foreach ((string name, ExpressionSyntax valueExpressionSyntax) in builderOptionReader.Assignments(
      configureExpressionSyntax,
      static name => name is "ShowPerCommandHelpRoutes" or "ShowReplCommandsInCli" or "ShowCompletionRoutes" or "ExcludePatterns"))
    {
      switch (name)
      {
        case "ShowPerCommandHelpRoutes":
          helpModel = helpModel with { ShowPerCommandHelpRoutes = builderOptionReader.Constant(valueExpressionSyntax, false) };
          break;
        case "ShowReplCommandsInCli":
          helpModel = helpModel with { ShowReplCommandsInCli = builderOptionReader.Constant(valueExpressionSyntax, false) };
          break;
        case "ShowCompletionRoutes":
          helpModel = helpModel with { ShowCompletionRoutes = builderOptionReader.Constant(valueExpressionSyntax, false) };
          break;
        case "ExcludePatterns":
          helpModel = helpModel with { ExcludePatternsEquatableArray = ExtractPatterns(valueExpressionSyntax, builderOptionReader) };
          break;
      }
    }

    return helpModel;
  }

  private static EquatableArray<string> ExtractPatterns(ExpressionSyntax valueExpressionSyntax, BuilderOptionReader builderOptionReader)
  {
    List<string> patterns = [];
    if (valueExpressionSyntax is CollectionExpressionSyntax collectionExpressionSyntax)
    {
      foreach (CollectionElementSyntax collectionElementSyntax in collectionExpressionSyntax.Elements)
      {
        if (collectionElementSyntax is ExpressionElementSyntax expressionElementSyntax)
          patterns.Add(builderOptionReader.Constant(expressionElementSyntax.Expression, ""));
        else
          builderOptionReader.Unsupported(collectionElementSyntax);
      }
    }
    else
    {
      InitializerExpressionSyntax? initializerExpressionSyntax = valueExpressionSyntax switch
      {
        ImplicitArrayCreationExpressionSyntax implicitArrayCreationExpressionSyntax => implicitArrayCreationExpressionSyntax.Initializer,
        ArrayCreationExpressionSyntax arrayCreationExpressionSyntax => arrayCreationExpressionSyntax.Initializer,
        BaseObjectCreationExpressionSyntax baseObjectCreationExpressionSyntax => baseObjectCreationExpressionSyntax.Initializer,
        _ => null
      };
      if (initializerExpressionSyntax is null)
      {
        builderOptionReader.Unsupported(valueExpressionSyntax);
      }
      else
      {
        foreach (ExpressionSyntax itemExpressionSyntax in initializerExpressionSyntax.Expressions)
          patterns.Add(builderOptionReader.Constant(itemExpressionSyntax, ""));
      }
    }

    return [.. patterns];
  }
}
