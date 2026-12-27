#region Purpose
// ServiceExtractor partial: builder chain extraction and AddLogging configuration extraction.
#endregion

#region Design
// - The first Microsoft.Extensions.Logging AddLogging call in a body wins.
// - AddLogging() without a configure delegate registers a factory with no providers, so it is an empty
//   configuration, not "no logging".
// - The configure delegate is found by its parameter type: extension calls carry the IServiceCollection
//   receiver as an argument in both reduced and static forms, which also covers named arguments.
// - Method groups and delegate variables are not supported: the delegate may be unreachable from the
//   generated class and an empty factory would silently drop the user's providers. Leaving logging
//   unconfigured keeps NURU_H007 warning about it.
// - For a method group, the method's own syntax tree may differ from the current one, so its semantic model
//   is fetched separately.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ServiceExtractor
{
  public static ServiceExtractionResult ExtractFromChain
  (
    IEnumerable<InvocationExpressionSyntax> builderChain,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ServiceExtractionResult serviceExtractionResult = ServiceExtractionResult.EmptyServiceExtractionResult;

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in builderChain)
    {
      string? methodName = GetMethodName(invocationExpressionSyntax);
      if (methodName == "ConfigureServices")
      {
        ServiceExtractionResult extractedServiceExtractionResult = Extract(invocationExpressionSyntax, semanticModel, cancellationToken);
        serviceExtractionResult = serviceExtractionResult.Merge(extractedServiceExtractionResult);
      }
    }

    return serviceExtractionResult;
  }

  public static LoggingConfiguration? ExtractLoggingConfiguration
  (
    InvocationExpressionSyntax configureServicesInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? argumentListSyntax = configureServicesInvocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return ExtractLoggingFromLambdaBody(lambdaExpressionSyntax.Body, semanticModel, cancellationToken);
    }

    if (configureExpressionSyntax is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      return ExtractLoggingFromMethodGroup(configureExpressionSyntax, semanticModel, cancellationToken);
    }

    return null;
  }

  private static LoggingConfiguration? ExtractLoggingFromLambdaBody
  (
    CSharpSyntaxNode bodyCSharpSyntaxNode,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    IEnumerable<InvocationExpressionSyntax> invocations = bodyCSharpSyntaxNode.DescendantNodesAndSelf()
      .OfType<InvocationExpressionSyntax>();

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in invocations)
    {
      if (semanticModel.GetOperation(invocationExpressionSyntax, cancellationToken) is not IInvocationOperation invocationOperation
        || !IsAddLoggingMethod(invocationOperation.TargetMethod))
      {
        continue;
      }

      return ExtractLoggingLambdaBody(invocationOperation, semanticModel, cancellationToken);
    }

    return null;
  }

  private static bool IsAddLoggingMethod(IMethodSymbol methodSymbol)
  {
    IMethodSymbol targetMethodSymbol = methodSymbol.ReducedFrom ?? methodSymbol;
    return targetMethodSymbol.Name == "AddLogging"
      && targetMethodSymbol.ContainingType?.ToDisplayString() == "Microsoft.Extensions.DependencyInjection.LoggingServiceCollectionExtensions";
  }

  private static LoggingConfiguration? ExtractLoggingFromMethodGroup
  (
    ExpressionSyntax methodGroupExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(methodGroupExpressionSyntax, cancellationToken);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
      return null;

    SyntaxReference? syntaxReference = methodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
    if (syntaxReference is null)
      return null;

    Microsoft.CodeAnalysis.SyntaxNode? methodSyntaxNode = syntaxReference.GetSyntax(cancellationToken);

    CSharpSyntaxNode? methodBodyCSharpSyntaxNode = methodSyntaxNode switch
    {
      MethodDeclarationSyntax methodDeclarationSyntax => (CSharpSyntaxNode?)methodDeclarationSyntax.Body ?? methodDeclarationSyntax.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunctionStatementSyntax => (CSharpSyntaxNode?)localFunctionStatementSyntax.Body ?? localFunctionStatementSyntax.ExpressionBody?.Expression,
      _ => null
    };

    if (methodBodyCSharpSyntaxNode is null)
      return null;

    SemanticModel methodSemanticModel = semanticModel.ForNode(methodSyntaxNode);

    return ExtractLoggingFromLambdaBody(methodBodyCSharpSyntaxNode, methodSemanticModel, cancellationToken);
  }

  private static LoggingConfiguration? ExtractLoggingLambdaBody(IInvocationOperation addLoggingInvocationOperation, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    IArgumentOperation? configureArgumentOperation = addLoggingInvocationOperation.Arguments.FirstOrDefault(argumentOperation =>
      argumentOperation.Parameter?.Type is INamedTypeSymbol { Name: "Action", TypeArguments: [{ Name: "ILoggingBuilder" }] });

    if (configureArgumentOperation is null)
      return new LoggingConfiguration(string.Empty);

    Microsoft.CodeAnalysis.SyntaxNode configureSyntaxNode = configureArgumentOperation.Value.Syntax;

    if (configureSyntaxNode is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      string bodyText = LambdaBodyQualifier.Qualify(lambdaExpressionSyntax.Body, semanticModel, cancellationToken).Trim();

      string parameterName = lambdaExpressionSyntax switch
      {
        SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.Text,
        ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax when parenthesizedLambdaExpressionSyntax.ParameterList.Parameters.Count == 1
          => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.Text,
        _ => "builder"
      };

      return new LoggingConfiguration(bodyText, parameterName);
    }

    if (configureSyntaxNode is AnonymousMethodExpressionSyntax { ParameterList.Parameters.Count: 1 } anonymousMethodExpressionSyntax)
    {
      return new LoggingConfiguration(
        LambdaBodyQualifier.Qualify(anonymousMethodExpressionSyntax.Block, semanticModel, cancellationToken).Trim(),
        anonymousMethodExpressionSyntax.ParameterList.Parameters[0].Identifier.Text);
    }

    return null;
  }
}
