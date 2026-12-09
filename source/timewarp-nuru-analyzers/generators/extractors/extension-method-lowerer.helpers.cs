#region Purpose
// Argument checks, chain flattening and method symbol helpers (ExtensionMethodLowerer partial).
#endregion

#region Design
// - ILSpy emits extension calls as static method calls with the collection as first argument (e.g.
//   `AddSingleton<T>(services)`), so call shape checks must accept both forms.
// - Prefer the call-site constructed method: ReducedFrom is the unbound definition whose TypeArguments are
//   still type parameters.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ExtensionMethodLowerer
{
  private static bool HasUnlowerableArguments(InvocationExpressionSyntax invocationExpressionSyntax, string? collectionParameterName)
  {
    if (ServiceExtractor.IsFactoryDelegate(invocationExpressionSyntax))
      return true;

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return false;

    foreach (ArgumentSyntax argumentSyntax in argumentListSyntax.Arguments)
    {
      if (argumentSyntax.Expression is TypeOfExpressionSyntax typeOfExpressionSyntax)
      {
        if (typeOfExpressionSyntax.Type is GenericNameSyntax genericNameSyntax && genericNameSyntax.IsUnboundGenericName)
          return true;
        continue;
      }

      if (argumentSyntax.Expression is IdentifierNameSyntax identifierNameSyntax
          && collectionParameterName is not null
          && identifierNameSyntax.Identifier.Text == collectionParameterName)
      {
        continue;
      }

      return true;
    }

    return false;
  }

  private static bool IsOpenGeneric(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is ITypeParameterSymbol)
      return true;

    if (typeSymbol is INamedTypeSymbol namedTypeSymbol)
    {
      if (namedTypeSymbol.IsUnboundGenericType)
        return true;

      if (namedTypeSymbol.IsGenericType)
      {
        foreach (ITypeSymbol argumentTypeSymbol in namedTypeSymbol.TypeArguments)
        {
          if (IsOpenGeneric(argumentTypeSymbol))
            return true;
        }
      }
    }

    return false;
  }

  private static bool AlreadyRegistered(List<ServiceDefinition> services, string serviceTypeName)
  {
    string normalized = NormalizeTypeName(serviceTypeName);
    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (string.Equals(NormalizeTypeName(serviceDefinition.ServiceTypeName), normalized, StringComparison.Ordinal))
        return true;
    }

    return false;
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName[8..] : typeName;
  }

  internal static List<InvocationExpressionSyntax> FlattenChain(ExpressionSyntax expressionSyntax)
  {
    List<InvocationExpressionSyntax> chain = [];
    ExpressionSyntax currentExpressionSyntax = expressionSyntax;
    while (currentExpressionSyntax is InvocationExpressionSyntax invocationExpressionSyntax)
    {
      chain.Add(invocationExpressionSyntax);
      if (invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
        currentExpressionSyntax = memberAccessExpressionSyntax.Expression;
      else
        break;
    }

    chain.Reverse();
    return chain;
  }

  private static bool ReceiverIsCollectionParameter(InvocationExpressionSyntax innermostInvocationExpressionSyntax, string? collectionParameterName)
  {
    if (collectionParameterName is null)
      return false;

    if (innermostInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax
        && memberAccessExpressionSyntax.Expression is IdentifierNameSyntax receiverIdentifierNameSyntax
        && receiverIdentifierNameSyntax.Identifier.Text == collectionParameterName)
    {
      return true;
    }

    if (innermostInvocationExpressionSyntax.ArgumentList.Arguments.Count > 0
        && innermostInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression is IdentifierNameSyntax firstArgumentIdentifierNameSyntax
        && firstArgumentIdentifierNameSyntax.Identifier.Text == collectionParameterName)
    {
      return true;
    }

    return false;
  }

  private static IMethodSymbol? GetMethodSymbol
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);
    return symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
  }

  private static ImmutableDictionary<string, ITypeSymbol> MapTypeArguments
  (
    IMethodSymbol identityMethodSymbol,
    IMethodSymbol constructedMethodSymbol,
    ImmutableDictionary<string, ITypeSymbol> parentTypeArgs
  )
  {
    ImmutableDictionary<string, ITypeSymbol>.Builder builder =
      ImmutableDictionary.CreateBuilder<string, ITypeSymbol>(StringComparer.Ordinal);

    ImmutableArray<ITypeSymbol> typeArguments = constructedMethodSymbol.TypeArguments;
    if (typeArguments.IsDefaultOrEmpty && constructedMethodSymbol.ReducedFrom is not null)
      typeArguments = constructedMethodSymbol.ReducedFrom.TypeArguments;

    for (int i = 0; i < identityMethodSymbol.TypeParameters.Length && i < typeArguments.Length; i++)
    {
      ITypeSymbol argumentTypeSymbol = SubstituteType(typeArguments[i], parentTypeArgs);
      builder[identityMethodSymbol.TypeParameters[i].Name] = argumentTypeSymbol;
    }

    return builder.ToImmutable();
  }

  private static string? GetCollectionParameterName(IMethodSymbol methodSymbol)
  {
    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      if (IsServiceCollection(parameterSymbol.Type))
        return parameterSymbol.Name;
    }

    return methodSymbol.Parameters.Length > 0 ? methodSymbol.Parameters[0].Name : null;
  }

  private static bool IsVoidOrServiceCollection(ITypeSymbol typeSymbol)
  {
    return typeSymbol.SpecialType == SpecialType.System_Void || IsServiceCollection(typeSymbol);
  }

  private static bool IsServiceCollection(ITypeSymbol typeSymbol)
  {
    return typeSymbol.Name == "IServiceCollection"
      && typeSymbol.ContainingNamespace.ToDisplayString() == "Microsoft.Extensions.DependencyInjection";
  }
}
