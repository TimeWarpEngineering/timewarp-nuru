#region Purpose
// Finds [Operation] and [NuruRoute] endpoint types that live in a referenced assembly.
#endregion

#region Design
// Discovery is opt-in, so a referenced assembly never adds a surprise route:
// - [assembly: NuruEndpointAssembly(typeof(X))] adds every endpoint type in X's assembly to the
//   discovery pool, like a type declared in source.
// - Map<T>() on a referenced endpoint type adds that one endpoint, for that app only.
// A type in this compilation is skipped: the source pipeline already extracts it.
// A type must be a class or record class that generated code can name from this compilation.
// The generator and the JSON context MSBuild task share these rules.
// - Each endpoint type carries the attribute location so diagnostics can point at the declaring attribute.
// - A `Map<T>()` of a type whose assembly an `[assembly: NuruEndpointAssembly]` already adds needs no second
//   extraction.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReferencedEndpointLocator
{
  internal const string AssemblyAttributeMetadataName = "TimeWarp.Nuru.NuruEndpointAssemblyAttribute";
  private const string OperationAttributeMetadataName = "TimeWarp.Contracts.OperationAttribute";
  private const string NuruRouteAttributeMetadataName = "TimeWarp.Nuru.NuruRouteAttribute";

  internal static ImmutableArray<(INamedTypeSymbol Type, Location Location)> FromAssemblyAttributes
  (
    Compilation compilation,
    IEnumerable<AttributeData> attributes,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<(INamedTypeSymbol Type, Location Location)>.Builder typesBuilder =
      ImmutableArray.CreateBuilder<(INamedTypeSymbol Type, Location Location)>();
    HashSet<IAssemblySymbol> seen = [with(SymbolEqualityComparer.Default)];

    foreach (AttributeData attributeData in attributes)
    {
      if (attributeData.AttributeClass?.ToDisplayString() != AssemblyAttributeMetadataName)
        continue;

      if (attributeData.ConstructorArguments.Length != 1
          || attributeData.ConstructorArguments[0].Value is not ITypeSymbol markerTypeSymbol
          || markerTypeSymbol.TypeKind == TypeKind.Error
          || markerTypeSymbol.ContainingAssembly is not IAssemblySymbol assemblySymbol)
      {
        continue;
      }

      if (EndpointExtractor.IsDeclaredIn(compilation, markerTypeSymbol) || !seen.Add(assemblySymbol))
        continue;

      Location location = attributeData.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation()
        ?? Location.None;
      CollectEndpointTypes(compilation, assemblySymbol.GlobalNamespace, location, typesBuilder, cancellationToken);
    }

    return typesBuilder.ToImmutable();
  }

  internal static ImmutableArray<(INamedTypeSymbol Type, Location Location)> FromAssemblyAttributes
  (
    Compilation compilation,
    CancellationToken cancellationToken
  ) =>
    FromAssemblyAttributes(compilation, compilation.Assembly.GetAttributes(), cancellationToken);

  internal static bool IsGenericMapCall(Microsoft.CodeAnalysis.SyntaxNode syntaxNode) =>
    syntaxNode is InvocationExpressionSyntax
    {
      Expression: MemberAccessExpressionSyntax
      {
        Name: GenericNameSyntax { Identifier.ValueText: "Map", TypeArgumentList.Arguments.Count: 1 }
      },
      ArgumentList.Arguments.Count: 0
    };

  internal static INamedTypeSymbol? MapTypeArgument
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (!IsGenericMapCall(invocationExpressionSyntax))
      return null;

    GenericNameSyntax genericNameSyntax = (GenericNameSyntax)((MemberAccessExpressionSyntax)invocationExpressionSyntax.Expression).Name;
    TypeSyntax typeSyntax = genericNameSyntax.TypeArgumentList.Arguments[0];
    if (TypeSyntaxResolver.ResolveType(semanticModel, typeSyntax, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return null;

    Compilation compilation = semanticModel.Compilation;
    if (EndpointExtractor.IsDeclaredIn(compilation, namedTypeSymbol) || IsNamedByAssemblyAttribute(compilation, namedTypeSymbol.ContainingAssembly))
      return null;

    return IsEndpointType(compilation, namedTypeSymbol) ? namedTypeSymbol : null;
  }

  private static bool IsNamedByAssemblyAttribute(Compilation compilation, IAssemblySymbol? assemblySymbol)
  {
    if (assemblySymbol is null)
      return false;

    foreach (AttributeData attributeData in compilation.Assembly.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() == AssemblyAttributeMetadataName
          && attributeData.ConstructorArguments.Length == 1
          && attributeData.ConstructorArguments[0].Value is ITypeSymbol markerTypeSymbol
          && SymbolEqualityComparer.Default.Equals(markerTypeSymbol.ContainingAssembly, assemblySymbol))
      {
        return true;
      }
    }

    return false;
  }

  internal static bool IsEndpointType(Compilation compilation, INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.TypeKind != TypeKind.Class || namedTypeSymbol.IsStatic || namedTypeSymbol.IsGenericType)
      return false;

    if (!HasEndpointAttribute(namedTypeSymbol))
      return false;

    return EndpointExtractor.IsAccessibleFrom(compilation, namedTypeSymbol);
  }

  private static bool HasEndpointAttribute(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      string? name = attributeData.AttributeClass?.ToDisplayString();
      if (name is OperationAttributeMetadataName or NuruRouteAttributeMetadataName)
        return true;
    }

    return false;
  }

  private static void CollectEndpointTypes
  (
    Compilation compilation,
    INamespaceSymbol namespaceSymbol,
    Location location,
    ImmutableArray<(INamedTypeSymbol Type, Location Location)>.Builder typesBuilder,
    CancellationToken cancellationToken
  )
  {
    cancellationToken.ThrowIfCancellationRequested();
    foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
      CollectEndpointType(compilation, namedTypeSymbol, location, typesBuilder);

    foreach (INamespaceSymbol childNamespaceSymbol in namespaceSymbol.GetNamespaceMembers())
      CollectEndpointTypes(compilation, childNamespaceSymbol, location, typesBuilder, cancellationToken);
  }

  private static void CollectEndpointType
  (
    Compilation compilation,
    INamedTypeSymbol namedTypeSymbol,
    Location location,
    ImmutableArray<(INamedTypeSymbol Type, Location Location)>.Builder typesBuilder
  )
  {
    if (IsEndpointType(compilation, namedTypeSymbol))
      typesBuilder.Add((namedTypeSymbol, location));

    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
      CollectEndpointType(compilation, nestedNamedTypeSymbol, location, typesBuilder);
  }
}
