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
    InvocationExpressionSyntax configureServicesInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? argumentListSyntax = configureServicesInvocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return [];

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return ExtractHttpClientsFromLambdaBody(lambdaExpressionSyntax.Body, semanticModel, cancellationToken);
    }

    if (configureExpressionSyntax is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      return ExtractHttpClientsFromMethodGroup(configureExpressionSyntax, semanticModel, cancellationToken);
    }

    return [];
  }

  private static ImmutableArray<HttpClientConfiguration> ExtractHttpClientsFromLambdaBody
  (
    CSharpSyntaxNode bodyCSharpSyntaxNode,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<HttpClientConfiguration>.Builder configsBuilder = ImmutableArray.CreateBuilder<HttpClientConfiguration>();

    IEnumerable<InvocationExpressionSyntax> invocations = bodyCSharpSyntaxNode.DescendantNodesAndSelf()
      .OfType<InvocationExpressionSyntax>();

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in invocations)
    {
      string? methodName = GetMethodName(invocationExpressionSyntax);
      if (methodName == "AddHttpClient")
      {
        HttpClientConfiguration? httpClientConfiguration = ExtractHttpClientConfiguration(invocationExpressionSyntax, semanticModel, cancellationToken);
        if (httpClientConfiguration is not null)
        {
          configsBuilder.Add(httpClientConfiguration);
        }
      }
    }

    return configsBuilder.ToImmutable();
  }

  private static ImmutableArray<HttpClientConfiguration> ExtractHttpClientsFromMethodGroup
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
      return [];

    SyntaxReference? syntaxReference = methodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
    if (syntaxReference is null)
      return [];

    Microsoft.CodeAnalysis.SyntaxNode? methodSyntaxNode = syntaxReference.GetSyntax(cancellationToken);

    CSharpSyntaxNode? methodBodyCSharpSyntaxNode = methodSyntaxNode switch
    {
      MethodDeclarationSyntax methodDeclarationSyntax => (CSharpSyntaxNode?)methodDeclarationSyntax.Body ?? methodDeclarationSyntax.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunctionStatementSyntax => (CSharpSyntaxNode?)localFunctionStatementSyntax.Body ?? localFunctionStatementSyntax.ExpressionBody?.Expression,
      _ => null
    };

    if (methodBodyCSharpSyntaxNode is null)
      return [];

    SemanticModel methodSemanticModel = methodSyntaxNode.SyntaxTree == semanticModel.SyntaxTree
      ? semanticModel
      : semanticModel.Compilation.GetSemanticModel(methodSyntaxNode.SyntaxTree);

    return ExtractHttpClientsFromLambdaBody(methodBodyCSharpSyntaxNode, methodSemanticModel, cancellationToken);
  }

  private static HttpClientConfiguration? ExtractHttpClientConfiguration
  (
    InvocationExpressionSyntax addHttpClientInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    string? serviceTypeName = null;
    string? implementationTypeName = null;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(addHttpClientInvocationExpressionSyntax, cancellationToken);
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
      (serviceTypeName, implementationTypeName) = ExtractHttpClientTypesSyntactically(addHttpClientInvocationExpressionSyntax, semanticModel, cancellationToken);
    }

    string? lambdaBody = null;
    string lambdaParamName = "client";

    ArgumentListSyntax? argumentListSyntax = addHttpClientInvocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      ExpressionSyntax lastArgumentExpressionSyntax = argumentListSyntax.Arguments[^1].Expression;

      if (lastArgumentExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
      {
        lambdaBody = lambdaExpressionSyntax.Body.ToFullString().Trim();

        lambdaParamName = lambdaExpressionSyntax switch
        {
          SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.Text,
          ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax when parenthesizedLambdaExpressionSyntax.ParameterList.Parameters.Count == 1
            => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.Text,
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
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    GenericNameSyntax? genericNameSyntax = invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name as GenericNameSyntax,
      GenericNameSyntax gGenericNameSyntax => gGenericNameSyntax,
      _ => null
    };

    if (genericNameSyntax?.TypeArgumentList.Arguments.Count is null or 0)
      return (null, null);

    TypeArgumentListSyntax typeArgumentListSyntax = genericNameSyntax.TypeArgumentList;

    TypeSyntax serviceTypeSyntax = typeArgumentListSyntax.Arguments[0];
    ITypeSymbol? serviceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, serviceTypeSyntax, cancellationToken);
    string? serviceTypeName = serviceTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    string? implTypeName = null;
    if (typeArgumentListSyntax.Arguments.Count > 1)
    {
      TypeSyntax implTypeSyntax = typeArgumentListSyntax.Arguments[1];
      ITypeSymbol? implTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, implTypeSyntax, cancellationToken);
      implTypeName = implTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    return (serviceTypeName, implTypeName);
  }
}
