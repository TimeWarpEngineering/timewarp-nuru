#region Purpose
// Lower pure IServiceCollection AddX scripts (in-project syntax or decompiled referenced bodies) into
// ServiceDefinitions.
#endregion

#region Design
// Bind internal types inside decompiled methods so accessibility can be checked from the app for NURU054.
// Follow DeclaringSyntaxReferences when the method is in this compilation — no decompiler.
// Referenced assemblies go through ILSpy on the lib/ implementation. Fail closed: any statement
// that is not a lowerable collection call (or a same-assembly helper that is also only that)
// aborts the whole user-facing AddX. Never partial-lower. Type arguments from the call site
// substitute into generic AddX<T> bodies. TryAdd* consults the accumulated model so user
// lines and inlined library calls share one order.
// - When TryLower fails, the caller must report NURU052 and discard any partial services.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ExtensionMethodLowerer
{
  internal static bool TryLower
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    IReadOnlyList<ServiceDefinition> alreadyRegistered,
    Location userFacingLocation,
    CancellationToken cancellationToken,
    out ImmutableArray<ServiceDefinition> services
  )
  {
    services = [];
    ArgumentNullException.ThrowIfNull(invocationExpressionSyntax);
    ArgumentNullException.ThrowIfNull(semanticModel);
    ArgumentNullException.ThrowIfNull(alreadyRegistered);

    IMethodSymbol? methodSymbol = GetMethodSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);
    if (methodSymbol is null)
      return false;

    IMethodSymbol unreducedMethodSymbol = methodSymbol.ReducedFrom ?? methodSymbol;
    if (!IsVoidOrServiceCollection(unreducedMethodSymbol.ReturnType))
      return false;

    List<ServiceDefinition> accumulator = [.. alreadyRegistered];
    int start = accumulator.Count;
    HashSet<IMethodSymbol> visiting = [with(SymbolEqualityComparer.Default)];

    ImmutableDictionary<string, ITypeSymbol> emptyTypeArgs = [];
    if (!TryLowerMethod(
      unreducedMethodSymbol,
      methodSymbol,
      semanticModel.Compilation,
      emptyTypeArgs,
      accumulator,
      visiting,
      userFacingLocation,
      cancellationToken))
    {
      return false;
    }

    services = [.. accumulator.Skip(start)];
    return true;
  }

  private static bool TryLowerMethod
  (
    IMethodSymbol unreducedMethodSymbol,
    IMethodSymbol constructedMethodSymbol,
    Compilation compilation,
    ImmutableDictionary<string, ITypeSymbol> parentTypeArgs,
    List<ServiceDefinition> accumulator,
    HashSet<IMethodSymbol> visiting,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    IMethodSymbol identityMethodSymbol = unreducedMethodSymbol.OriginalDefinition;
    if (!visiting.Add(identityMethodSymbol))
      return false;

    try
    {
      ImmutableDictionary<string, ITypeSymbol> typeArgs = MapTypeArguments(identityMethodSymbol, constructedMethodSymbol, parentTypeArgs);

      SyntaxReference? syntaxReference = identityMethodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
      if (syntaxReference is not null)
      {
        return TryLowerFromSyntax(
          syntaxReference,
          identityMethodSymbol,
          compilation,
          typeArgs,
          accumulator,
          visiting,
          userFacingLocation,
          cancellationToken);
      }

      return TryLowerFromDecompile(
        identityMethodSymbol,
        compilation,
        typeArgs,
        accumulator,
        visiting,
        userFacingLocation,
        cancellationToken);
    }
    finally
    {
      visiting.Remove(identityMethodSymbol);
    }
  }

  private static bool TryLowerFromSyntax
  (
    SyntaxReference syntaxReference,
    IMethodSymbol identityMethodSymbol,
    Compilation compilation,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    List<ServiceDefinition> accumulator,
    HashSet<IMethodSymbol> visiting,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    Microsoft.CodeAnalysis.SyntaxNode methodSyntaxNode = syntaxReference.GetSyntax(cancellationToken);
    CSharpSyntaxNode? bodyCSharpSyntaxNode = methodSyntaxNode switch
    {
      MethodDeclarationSyntax methodDeclarationSyntax => (CSharpSyntaxNode?)methodDeclarationSyntax.Body ?? methodDeclarationSyntax.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunctionStatementSyntax => (CSharpSyntaxNode?)localFunctionStatementSyntax.Body ?? localFunctionStatementSyntax.ExpressionBody?.Expression,
      _ => null
    };

    if (bodyCSharpSyntaxNode is null)
      return false;

    SemanticModel semanticModel = compilation.GetSemanticModel(methodSyntaxNode.SyntaxTree);
    string? collectionParameterName = GetCollectionParameterName(identityMethodSymbol);
    return TryLowerBody(
      bodyCSharpSyntaxNode,
      semanticModel,
      compilation,
      identityMethodSymbol,
      typeArgs,
      collectionParameterName,
      accumulator,
      visiting,
      userFacingLocation,
      cancellationToken);
  }

  private static bool TryLowerFromDecompile
  (
    IMethodSymbol identityMethodSymbol,
    Compilation compilation,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    List<ServiceDefinition> accumulator,
    HashSet<IMethodSymbol> visiting,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    ReferencedMethodDecompiler.CachedDecompile decompiledCachedDecompile = ReferencedMethodDecompiler.Decompile(identityMethodSymbol, compilation);
    if (!decompiledCachedDecompile.Success || string.IsNullOrWhiteSpace(decompiledCachedDecompile.Source))
      return false;

    string containingNamespace = identityMethodSymbol.ContainingNamespace.IsGlobalNamespace
      ? string.Empty
      : identityMethodSymbol.ContainingNamespace.ToDisplayString();

    string wrapper = WrapDecompiledMethod(decompiledCachedDecompile.Source, containingNamespace);
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(wrapper, cancellationToken: cancellationToken);
    CSharpCompilation dummyCSharpCompilation = CSharpCompilation.Create(
      assemblyName: "NuruDecompiledAddX",
      syntaxTrees: [syntaxTree],
      references: compilation.References,
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    SemanticModel dummySemanticModel = dummyCSharpCompilation.GetSemanticModel(syntaxTree, ignoreAccessibility: true);
    MethodDeclarationSyntax? methodDeclarationSyntax = syntaxTree.GetRoot(cancellationToken)
      .DescendantNodes()
      .OfType<MethodDeclarationSyntax>()
      .FirstOrDefault();

    if (methodDeclarationSyntax is null)
      return false;

    CSharpSyntaxNode? bodyCSharpSyntaxNode = (CSharpSyntaxNode?)methodDeclarationSyntax.Body ?? methodDeclarationSyntax.ExpressionBody?.Expression;
    if (bodyCSharpSyntaxNode is null)
      return false;

    string? collectionParameterName = methodDeclarationSyntax.ParameterList.Parameters
      .Select(static parameterSyntax => parameterSyntax.Identifier.Text)
      .FirstOrDefault();

    if (string.IsNullOrEmpty(collectionParameterName))
      collectionParameterName = GetCollectionParameterName(identityMethodSymbol);

    return TryLowerBody(
      bodyCSharpSyntaxNode,
      dummySemanticModel,
      compilation,
      identityMethodSymbol,
      typeArgs,
      collectionParameterName,
      accumulator,
      visiting,
      userFacingLocation,
      cancellationToken);
  }

  private static string WrapDecompiledMethod(string decompiledSource, string containingNamespace)
  {
    string usingNamespace = string.IsNullOrEmpty(containingNamespace)
      ? string.Empty
      : $"using {containingNamespace};\n";

    return
      "#nullable disable\n"
      + "using System;\n"
      + "using Microsoft.Extensions.DependencyInjection;\n"
      + "using Microsoft.Extensions.DependencyInjection.Extensions;\n"
      + usingNamespace
      + "static class __NuruDecompiledHolder\n"
      + "{\n"
      + decompiledSource + "\n"
      + "}";
  }

  private static bool TryLowerBody
  (
    CSharpSyntaxNode bodyCSharpSyntaxNode,
    SemanticModel semanticModel,
    Compilation compilation,
    IMethodSymbol identityMethodSymbol,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    string? collectionParameterName,
    List<ServiceDefinition> accumulator,
    HashSet<IMethodSymbol> visiting,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    if (bodyCSharpSyntaxNode is ExpressionSyntax expressionSyntax)
      return TryLowerExpression(expressionSyntax, semanticModel, compilation, identityMethodSymbol, typeArgs, collectionParameterName, accumulator, visiting, userFacingLocation, cancellationToken);

    if (bodyCSharpSyntaxNode is not BlockSyntax blockSyntax)
      return false;

    foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
    {
      cancellationToken.ThrowIfCancellationRequested();

      switch (statementSyntax)
      {
        case EmptyStatementSyntax:
          continue;
        case ReturnStatementSyntax returnStatementSyntax:
          if (returnStatementSyntax.Expression is null)
            continue;
          if (!TryLowerExpression(returnStatementSyntax.Expression, semanticModel, compilation, identityMethodSymbol, typeArgs, collectionParameterName, accumulator, visiting, userFacingLocation, cancellationToken))
            return false;
          break;
        case ExpressionStatementSyntax expressionStatementSyntax:
          if (!TryLowerExpression(expressionStatementSyntax.Expression, semanticModel, compilation, identityMethodSymbol, typeArgs, collectionParameterName, accumulator, visiting, userFacingLocation, cancellationToken))
            return false;
          break;
        default:
          return false;
      }
    }

    return true;
  }

  private static bool TryLowerExpression
  (
    ExpressionSyntax expressionSyntax,
    SemanticModel semanticModel,
    Compilation compilation,
    IMethodSymbol identityMethodSymbol,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    string? collectionParameterName,
    List<ServiceDefinition> accumulator,
    HashSet<IMethodSymbol> visiting,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    if (expressionSyntax is IdentifierNameSyntax identifierNameSyntax)
      return collectionParameterName is not null && identifierNameSyntax.Identifier.Text == collectionParameterName;

    if (expressionSyntax is not InvocationExpressionSyntax)
      return false;

    List<InvocationExpressionSyntax> chain = FlattenChain(expressionSyntax);
    if (chain.Count == 0)
      return false;

    if (!ReceiverIsCollectionParameter(chain[0], collectionParameterName))
      return false;

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in chain)
    {
      if (!TryLowerInvocation(invocationExpressionSyntax, semanticModel, compilation, identityMethodSymbol, typeArgs, collectionParameterName, accumulator, visiting, userFacingLocation, cancellationToken))
        return false;
    }

    return true;
  }

  private static bool TryLowerInvocation
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    Compilation compilation,
    IMethodSymbol enclosingMethodSymbol,
    ImmutableDictionary<string, ITypeSymbol> typeArgs,
    string? collectionParameterName,
    List<ServiceDefinition> accumulator,
    HashSet<IMethodSymbol> visiting,
    Location userFacingLocation,
    CancellationToken cancellationToken
  )
  {
    string? methodName = ServiceExtractor.GetInvocationMethodName(invocationExpressionSyntax);
    if (methodName is null)
      return false;

    if (ServiceRegistrationMethods.IsSpecialCased(methodName))
      return false;

    if (ServiceRegistrationMethods.TryGetLifetime(methodName, out ServiceLifetime serviceLifetime, out bool isTryAdd))
    {
      return TryAddLifetimeRegistration(
        invocationExpressionSyntax,
        semanticModel,
        compilation,
        typeArgs,
        serviceLifetime,
        isTryAdd,
        collectionParameterName,
        accumulator,
        userFacingLocation,
        cancellationToken);
    }

    IMethodSymbol? helperMethodSymbol = GetMethodSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);
    if (helperMethodSymbol is null)
      return false;

    IMethodSymbol unreducedHelperMethodSymbol = helperMethodSymbol.ReducedFrom ?? helperMethodSymbol;
    if (!SymbolEqualityComparer.Default.Equals(unreducedHelperMethodSymbol.ContainingAssembly, enclosingMethodSymbol.ContainingAssembly))
      return false;

    if (!IsVoidOrServiceCollection(unreducedHelperMethodSymbol.ReturnType))
      return false;

    return TryLowerMethod(
      unreducedHelperMethodSymbol,
      helperMethodSymbol,
      compilation,
      typeArgs,
      accumulator,
      visiting,
      userFacingLocation,
      cancellationToken);
  }
}
