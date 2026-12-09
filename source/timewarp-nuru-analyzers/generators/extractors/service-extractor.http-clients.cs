#region Purpose
// ServiceExtractor partial: AddHttpClient configuration extraction.
#endregion

#region Design
// - A configuration is returned only when at least a service type (typed client) is known; named clients are
//   not supported by this overload.
// - If semantic resolution of the type arguments fails, they are extracted syntactically from the generic
//   name.
// - A method group's syntax tree may differ from the current one, so its own semantic model is fetched.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ServiceExtractor
{
  public static ImmutableArray<HttpClientConfiguration> ExtractHttpClientConfigurations
  (
    InvocationExpressionSyntax configureServicesInvocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? args = configureServicesInvocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return [];

    ExpressionSyntax configureExpression = args.Arguments[0].Expression;

    if (configureExpression is LambdaExpressionSyntax lambda)
    {
      return ExtractHttpClientsFromLambdaBody(lambda.Body, semanticModel, cancellationToken);
    }

    if (configureExpression is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      return ExtractHttpClientsFromMethodGroup(configureExpression, semanticModel, cancellationToken);
    }

    return [];
  }

  private static ImmutableArray<HttpClientConfiguration> ExtractHttpClientsFromLambdaBody
  (
    CSharpSyntaxNode body,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<HttpClientConfiguration>.Builder configs = ImmutableArray.CreateBuilder<HttpClientConfiguration>();

    IEnumerable<InvocationExpressionSyntax> invocations = body.DescendantNodesAndSelf()
      .OfType<InvocationExpressionSyntax>();

    foreach (InvocationExpressionSyntax invocation in invocations)
    {
      string? methodName = GetMethodName(invocation);
      if (methodName == "AddHttpClient")
      {
        HttpClientConfiguration? config = ExtractHttpClientConfiguration(invocation, semanticModel, cancellationToken);
        if (config is not null)
        {
          configs.Add(config);
        }
      }
    }

    return configs.ToImmutable();
  }

  private static ImmutableArray<HttpClientConfiguration> ExtractHttpClientsFromMethodGroup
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
      return [];

    SyntaxReference? syntaxRef = methodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
    if (syntaxRef is null)
      return [];

    Microsoft.CodeAnalysis.SyntaxNode? methodSyntax = syntaxRef.GetSyntax(cancellationToken);

    CSharpSyntaxNode? methodBody = methodSyntax switch
    {
      MethodDeclarationSyntax method => (CSharpSyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunc => (CSharpSyntaxNode?)localFunc.Body ?? localFunc.ExpressionBody?.Expression,
      _ => null
    };

    if (methodBody is null)
      return [];

    SemanticModel methodSemanticModel = methodSyntax.SyntaxTree == semanticModel.SyntaxTree
      ? semanticModel
      : semanticModel.Compilation.GetSemanticModel(methodSyntax.SyntaxTree);

    return ExtractHttpClientsFromLambdaBody(methodBody, methodSemanticModel, cancellationToken);
  }

  private static HttpClientConfiguration? ExtractHttpClientConfiguration
  (
    InvocationExpressionSyntax addHttpClientInvocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    string? serviceTypeName = null;
    string? implementationTypeName = null;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(addHttpClientInvocation, cancellationToken);
    if (symbolInfo.Symbol is IMethodSymbol methodSymbol && methodSymbol.IsGenericMethod)
    {
      if (methodSymbol.TypeArguments.Length >= 1)
      {
        serviceTypeName = methodSymbol.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      }

      if (methodSymbol.TypeArguments.Length >= 2)
      {
        implementationTypeName = methodSymbol.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      }
    }

    if (serviceTypeName is null)
    {
      (serviceTypeName, implementationTypeName) = ExtractHttpClientTypesSyntactically(addHttpClientInvocation, semanticModel, cancellationToken);
    }

    string? lambdaBody = null;
    string lambdaParamName = "client";

    ArgumentListSyntax? args = addHttpClientInvocation.ArgumentList;
    if (args?.Arguments.Count > 0)
    {
      ExpressionSyntax lastArg = args.Arguments[^1].Expression;

      if (lastArg is LambdaExpressionSyntax lambda)
      {
        lambdaBody = lambda.Body.ToFullString().Trim();

        lambdaParamName = lambda switch
        {
          SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.Text,
          ParenthesizedLambdaExpressionSyntax paren when paren.ParameterList.Parameters.Count == 1
            => paren.ParameterList.Parameters[0].Identifier.Text,
          _ => "client"
        };
      }
    }

    if (serviceTypeName is null)
      return null;

    return new HttpClientConfiguration(
      ClientName: null,
      ServiceTypeName: serviceTypeName,
      ImplementationTypeName: implementationTypeName,
      ConfigurationLambdaBody: lambdaBody,
      LambdaParameterName: lambdaParamName
    );
  }

  private static (string? ServiceType, string? ImplementationType) ExtractHttpClientTypesSyntactically
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    GenericNameSyntax? genericName = invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name as GenericNameSyntax,
      GenericNameSyntax g => g,
      _ => null
    };

    if (genericName?.TypeArgumentList.Arguments.Count is null or 0)
      return (null, null);

    TypeArgumentListSyntax typeArgs = genericName.TypeArgumentList;

    TypeSyntax serviceTypeSyntax = typeArgs.Arguments[0];
    ITypeSymbol? serviceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, serviceTypeSyntax, cancellationToken);
    string? serviceTypeName = serviceTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    string? implTypeName = null;
    if (typeArgs.Arguments.Count > 1)
    {
      TypeSyntax implTypeSyntax = typeArgs.Arguments[1];
      ITypeSymbol? implTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, implTypeSyntax, cancellationToken);
      implTypeName = implTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    return (serviceTypeName, implTypeName);
  }
}
