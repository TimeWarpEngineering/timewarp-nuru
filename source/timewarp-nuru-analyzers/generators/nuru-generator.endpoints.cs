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
  private static bool IsRouteTypeDeclaration(RoslynSyntaxNode node) =>
    node is ClassDeclarationSyntax
    || (node is RecordDeclarationSyntax record
        && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword));

  private static bool HasNuruRouteAttribute(GeneratorAttributeSyntaxContext context)
  {
    if (context.TargetSymbol is not INamedTypeSymbol type)
      return false;

    foreach (AttributeData attribute in type.GetAttributes())
    {
      if (attribute.AttributeClass?.ToDisplayString() == NuruRouteAttributeFullName)
        return true;
    }

    return false;
  }

  private static EndpointWithLocationAndDiagnostics? ExtractEndpointWithLocation
  (
    GeneratorAttributeSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.TargetNode is not TypeDeclarationSyntax typeDeclaration || !IsRouteTypeDeclaration(typeDeclaration))
      return null;

    EndpointExtractionResult result = EndpointExtractor.Extract(
      typeDeclaration,
      context.SemanticModel,
      cancellationToken);

    Location location = Location.None;
    foreach (AttributeListSyntax attributeList in typeDeclaration.AttributeLists)
    {
      foreach (AttributeSyntax attribute in attributeList.Attributes)
      {
        string? name = attribute.Name switch
        {
          IdentifierNameSyntax id => id.Identifier.Text,
          QualifiedNameSyntax q => q.Right.Identifier.Text,
          _ => null
        };

        if (name is "NuruRoute" or "NuruRouteAttribute")
        {
          location = attribute.GetLocation();
          break;
        }

        if (name is "Operation" or "OperationAttribute" && location == Location.None)
          location = attribute.GetLocation();
      }

      if (location != Location.None)
        break;
    }

    if (result.Route is null && result.HasDiagnostics)
    {
      return new EndpointWithLocationAndDiagnostics(
        Pattern: null,
        Location: location,
        Route: null,
        Diagnostics: result.Diagnostics);
    }

    if (result.Route is null)
      return null;

    return new EndpointWithLocationAndDiagnostics(
      result.Route.EffectivePattern,
      location,
      result.Route,
      result.Diagnostics);
  }

  private static ImmutableArray<EndpointWithLocationAndDiagnostics?> ExtractAssemblyEndpoints
  (
    GeneratorAttributeSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    Compilation compilation = context.SemanticModel.Compilation;
    ImmutableArray<EndpointWithLocationAndDiagnostics?>.Builder endpoints =
      ImmutableArray.CreateBuilder<EndpointWithLocationAndDiagnostics?>();

    foreach ((INamedTypeSymbol type, Location location) in
             ReferencedEndpointLocator.FromAssemblyAttributes(compilation, context.Attributes, cancellationToken))
    {
      endpoints.Add(ExtractReferencedEndpoint(type, compilation, location, isExplicitOnly: false, cancellationToken));
    }

    return endpoints.ToImmutable();
  }

  private static EndpointWithLocationAndDiagnostics? ExtractMappedReferencedEndpoint
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax invocation)
      return null;

    INamedTypeSymbol? type = ReferencedEndpointLocator.MapTypeArgument(invocation, context.SemanticModel, cancellationToken);
    if (type is null)
      return null;

    return ExtractReferencedEndpoint(
      type,
      context.SemanticModel.Compilation,
      invocation.GetLocation(),
      isExplicitOnly: true,
      cancellationToken);
  }

  private static EndpointWithLocationAndDiagnostics? ExtractReferencedEndpoint
  (
    INamedTypeSymbol type,
    Compilation compilation,
    Location location,
    bool isExplicitOnly,
    CancellationToken cancellationToken
  )
  {
    EndpointExtractionResult result = EndpointExtractor.Extract(type, compilation, location, cancellationToken);
    if (result.Route is null)
    {
      return result.HasDiagnostics
        ? new EndpointWithLocationAndDiagnostics(null, location, null, result.Diagnostics)
        : null;
    }

    RouteDefinition route = result.Route with { IsExplicitOnly = isExplicitOnly };
    return new EndpointWithLocationAndDiagnostics(route.EffectivePattern, location, route, result.Diagnostics);
  }
}
