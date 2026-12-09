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
    ServiceExtractionResult result = ServiceExtractionResult.Empty;

    foreach (InvocationExpressionSyntax invocation in builderChain)
    {
      string? methodName = GetMethodName(invocation);
      if (methodName == "ConfigureServices")
      {
        ServiceExtractionResult extracted = Extract(invocation, semanticModel, cancellationToken);
        result = result.Merge(extracted);
      }
    }

    return result;
  }

  public static LoggingConfiguration? ExtractLoggingConfiguration
  (
    InvocationExpressionSyntax configureServicesInvocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? args = configureServicesInvocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return null;

    ExpressionSyntax configureExpression = args.Arguments[0].Expression;

    if (configureExpression is LambdaExpressionSyntax lambda)
    {
      return ExtractLoggingFromLambdaBody(lambda.Body, semanticModel, cancellationToken);
    }

    if (configureExpression is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      return ExtractLoggingFromMethodGroup(configureExpression, semanticModel, cancellationToken);
    }

    return null;
  }

  private static LoggingConfiguration? ExtractLoggingFromLambdaBody
  (
    CSharpSyntaxNode body,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    IEnumerable<InvocationExpressionSyntax> invocations = body.DescendantNodesAndSelf()
      .OfType<InvocationExpressionSyntax>();

    foreach (InvocationExpressionSyntax invocation in invocations)
    {
      if (semanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation
        || !IsAddLoggingMethod(operation.TargetMethod))
      {
        continue;
      }

      return ExtractLoggingLambdaBody(operation);
    }

    return null;
  }

  private static bool IsAddLoggingMethod(IMethodSymbol method)
  {
    IMethodSymbol target = method.ReducedFrom ?? method;
    return target.Name == "AddLogging"
      && target.ContainingType?.ToDisplayString() == "Microsoft.Extensions.DependencyInjection.LoggingServiceCollectionExtensions";
  }

  private static LoggingConfiguration? ExtractLoggingFromMethodGroup
  (
    ExpressionSyntax methodGroupExpression,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(methodGroupExpression, cancellationToken);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
      return null;

    SyntaxReference? syntaxRef = methodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
    if (syntaxRef is null)
      return null;

    Microsoft.CodeAnalysis.SyntaxNode? methodSyntax = syntaxRef.GetSyntax(cancellationToken);

    CSharpSyntaxNode? methodBody = methodSyntax switch
    {
      MethodDeclarationSyntax method => (CSharpSyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunc => (CSharpSyntaxNode?)localFunc.Body ?? localFunc.ExpressionBody?.Expression,
      _ => null
    };

    if (methodBody is null)
      return null;

    SemanticModel methodSemanticModel = methodSyntax.SyntaxTree == semanticModel.SyntaxTree
      ? semanticModel
      : semanticModel.Compilation.GetSemanticModel(methodSyntax.SyntaxTree);

    return ExtractLoggingFromLambdaBody(methodBody, methodSemanticModel, cancellationToken);
  }

  private static LoggingConfiguration? ExtractLoggingLambdaBody(IInvocationOperation addLoggingOperation)
  {
    IArgumentOperation? configureArgument = addLoggingOperation.Arguments.FirstOrDefault(argument =>
      argument.Parameter?.Type is INamedTypeSymbol { Name: "Action", TypeArguments: [{ Name: "ILoggingBuilder" }] });

    if (configureArgument is null)
      return new LoggingConfiguration(string.Empty);

    Microsoft.CodeAnalysis.SyntaxNode configureSyntax = configureArgument.Value.Syntax;

    if (configureSyntax is LambdaExpressionSyntax lambda)
    {
      string bodyText = lambda.Body.ToFullString().Trim();

      string parameterName = lambda switch
      {
        SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.Text,
        ParenthesizedLambdaExpressionSyntax paren when paren.ParameterList.Parameters.Count == 1
          => paren.ParameterList.Parameters[0].Identifier.Text,
        _ => "builder"
      };

      return new LoggingConfiguration(bodyText, parameterName);
    }

    if (configureSyntax is AnonymousMethodExpressionSyntax { ParameterList.Parameters.Count: 1 } anonymousMethod)
    {
      return new LoggingConfiguration(
        anonymousMethod.Block.ToFullString().Trim(),
        anonymousMethod.ParameterList.Parameters[0].Identifier.Text);
    }

    return null;
  }
}
