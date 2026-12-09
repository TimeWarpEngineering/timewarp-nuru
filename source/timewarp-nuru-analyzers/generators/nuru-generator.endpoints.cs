#region Purpose
// Endpoint class discovery and extraction, including referenced-assembly endpoints (NuruGenerator partial).
#endregion

#region Design
// - Classes and record classes are endpoints; record structs are not.
// - An [Operation] type that also has [NuruRoute] is skipped here because the route pipeline already extracts
//   it; this keeps its diagnostics from being reported twice.
// - An extraction with diagnostics but no route still returns the diagnostics; one with neither (for example
//   a missing Handler) is skipped.
// - Endpoint routes are keyed by EffectivePattern, not the attribute string, to avoid collisions between
//   endpoints.
// - Diagnostics for a referenced-assembly endpoint point at the opt-in site.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

public sealed partial class NuruGenerator : IIncrementalGenerator
{
  private static bool IsRouteTypeDeclaration(RoslynSyntaxNode syntaxNode) =>
    syntaxNode is ClassDeclarationSyntax
    || (syntaxNode is RecordDeclarationSyntax recordDeclarationSyntax
        && !recordDeclarationSyntax.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword));

  private static bool HasNuruRouteAttribute(GeneratorAttributeSyntaxContext generatorAttributeSyntaxContext)
  {
    if (generatorAttributeSyntaxContext.TargetSymbol is not INamedTypeSymbol namedTypeSymbol)
      return false;

    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() == NuruRouteAttributeFullName)
        return true;
    }

    return false;
  }

  private static EndpointWithLocationAndDiagnostics? ExtractEndpointWithLocation
  (
    GeneratorAttributeSyntaxContext generatorAttributeSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorAttributeSyntaxContext.TargetNode is not TypeDeclarationSyntax typeDeclarationSyntax || !IsRouteTypeDeclaration(typeDeclarationSyntax))
      return null;

    EndpointExtractionResult endpointExtractionResult = EndpointExtractor.Extract(
      typeDeclarationSyntax,
      generatorAttributeSyntaxContext.SemanticModel,
      cancellationToken);

    Location location = Location.None;
    foreach (AttributeListSyntax attributeListSyntax in typeDeclarationSyntax.AttributeLists)
    {
      foreach (AttributeSyntax attributeSyntax in attributeListSyntax.Attributes)
      {
        string? name = attributeSyntax.Name switch
        {
          IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
          QualifiedNameSyntax qualifiedNameSyntax => qualifiedNameSyntax.Right.Identifier.Text,
          _ => null
        };

        if (name is "NuruRoute" or "NuruRouteAttribute")
        {
          location = attributeSyntax.GetLocation();
          break;
        }

        if (name is "Operation" or "OperationAttribute" && location == Location.None)
          location = attributeSyntax.GetLocation();
      }

      if (location != Location.None)
        break;
    }

    if (endpointExtractionResult.RouteDefinition is null && endpointExtractionResult.HasDiagnostics)
    {
      return new EndpointWithLocationAndDiagnostics(
        Pattern: null,
        Location: location,
        RouteDefinition: null,
        Diagnostics: endpointExtractionResult.Diagnostics);
    }

    if (endpointExtractionResult.RouteDefinition is null)
      return null;

    return new EndpointWithLocationAndDiagnostics(
      endpointExtractionResult.RouteDefinition.EffectivePattern,
      location,
      endpointExtractionResult.RouteDefinition,
      endpointExtractionResult.Diagnostics);
  }

  private static ImmutableArray<EndpointWithLocationAndDiagnostics?> ExtractAssemblyEndpoints
  (
    GeneratorAttributeSyntaxContext generatorAttributeSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    Compilation compilation = generatorAttributeSyntaxContext.SemanticModel.Compilation;
    ImmutableArray<EndpointWithLocationAndDiagnostics?>.Builder endpointsBuilder =
      ImmutableArray.CreateBuilder<EndpointWithLocationAndDiagnostics?>();

    foreach ((INamedTypeSymbol namedTypeSymbol, Location location) in
             ReferencedEndpointLocator.FromAssemblyAttributes(compilation, generatorAttributeSyntaxContext.Attributes, cancellationToken))
    {
      endpointsBuilder.Add(ExtractReferencedEndpoint(namedTypeSymbol, compilation, location, isExplicitOnly: false, cancellationToken));
    }

    return endpointsBuilder.ToImmutable();
  }

  private static EndpointWithLocationAndDiagnostics? ExtractMappedReferencedEndpoint
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    INamedTypeSymbol? namedTypeSymbol = ReferencedEndpointLocator.MapTypeArgument(invocationExpressionSyntax, generatorSyntaxContext.SemanticModel, cancellationToken);
    if (namedTypeSymbol is null)
      return null;

    return ExtractReferencedEndpoint(
      namedTypeSymbol,
      generatorSyntaxContext.SemanticModel.Compilation,
      invocationExpressionSyntax.GetLocation(),
      isExplicitOnly: true,
      cancellationToken);
  }

  private static EndpointWithLocationAndDiagnostics? ExtractReferencedEndpoint
  (
    INamedTypeSymbol namedTypeSymbol,
    Compilation compilation,
    Location location,
    bool isExplicitOnly,
    CancellationToken cancellationToken
  )
  {
    EndpointExtractionResult endpointExtractionResult = EndpointExtractor.Extract(namedTypeSymbol, compilation, location, cancellationToken);
    if (endpointExtractionResult.RouteDefinition is null)
    {
      return endpointExtractionResult.HasDiagnostics
        ? new EndpointWithLocationAndDiagnostics(null, location, null, endpointExtractionResult.Diagnostics)
        : null;
    }

    RouteDefinition routeDefinition = endpointExtractionResult.RouteDefinition with { IsExplicitOnly = isExplicitOnly };
    return new EndpointWithLocationAndDiagnostics(routeDefinition.EffectivePattern, location, routeDefinition, endpointExtractionResult.Diagnostics);
  }
}
