#region Purpose
// Route and endpoint JSON type extraction helpers of GenerateNuruJsonContextTask.
#endregion

#region Design
// Extraction goes through DslInterpreter and EndpointExtractor, the same code the source generator
// uses, so delegate routes, [NuruRoute] classes and referenced-assembly endpoints (opt-in via
// [assembly: NuruEndpointAssembly] or Map<T>()) resolve by one set of rules.
// BuildLocator and AppExtractor find the same apps as the generator. Unexpected exceptions reach
// Execute and fail the build. The invoker's output strategy determines which results need JSON.
// Option members register only when they bind as one JSON value, with a trailing
// nullable mark removed. Referenced endpoints are found by the generator's own opt-ins: an
// assembly-level NuruEndpointAssembly attribute and the type argument of Map of T.
#endregion

namespace TimeWarp.Nuru.Build;

public partial class GenerateNuruJsonContextTask
{
  private void ExtractFromDelegateRoutes(
    CompilationUnitSyntax rootCompilationUnitSyntax,
    SemanticModel semanticModel,
    HashSet<string> jsonTypes,
    HashSet<string> jsonMemberTypes,
    CancellationToken cancellationToken)
  {
    foreach (InvocationExpressionSyntax invocationExpressionSyntax in rootCompilationUnitSyntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
      if (!BuildLocator.IsPotentialMatch(invocationExpressionSyntax))
        continue;

      ExtractionResult extractionResult = AppExtractor.ExtractFromBuildCall(invocationExpressionSyntax, semanticModel, cancellationToken);
      if (extractionResult.AppModel is not AppModel appModel)
        continue;

      foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
        AddRouteJsonTypes(routeDefinition, jsonTypes, jsonMemberTypes);
    }
  }

  private void ExtractFromEndpoints(
    CompilationUnitSyntax rootCompilationUnitSyntax,
    SemanticModel semanticModel,
    HashSet<string> jsonTypes,
    HashSet<string> jsonMemberTypes,
    CancellationToken cancellationToken)
  {
    IEnumerable<TypeDeclarationSyntax> typeDeclarations = rootCompilationUnitSyntax
      .DescendantNodes()
      .OfType<TypeDeclarationSyntax>()
      .Where(static typeDeclarationSyntax => typeDeclarationSyntax is ClassDeclarationSyntax
        || (typeDeclarationSyntax is RecordDeclarationSyntax recordDeclarationSyntax
            && !recordDeclarationSyntax.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword)))
      .Where(HasContractAttribute);

    foreach (TypeDeclarationSyntax classTypeDeclarationSyntax in typeDeclarations)
    {
      EndpointExtractionResult endpointExtractionResult = EndpointExtractor.Extract(classTypeDeclarationSyntax, semanticModel, cancellationToken);
      if (endpointExtractionResult.RouteDefinition is not null)
        AddRouteJsonTypes(endpointExtractionResult.RouteDefinition, jsonTypes, jsonMemberTypes);
    }
  }

  private void ExtractFromReferencedEndpoints(
    CSharpCompilation cSharpCompilation,
    List<SyntaxTree> syntaxTrees,
    HashSet<string> jsonTypes,
    HashSet<string> jsonMemberTypes,
    CancellationToken cancellationToken)
  {
    HashSet<INamedTypeSymbol> types = [with(SymbolEqualityComparer.Default)];
    foreach ((INamedTypeSymbol namedTypeSymbol, Location _) in ReferencedEndpointLocator.FromAssemblyAttributes(cSharpCompilation, cancellationToken))
      types.Add(namedTypeSymbol);

    foreach (SyntaxTree syntaxTree in syntaxTrees)
    {
      SemanticModel semanticModel = cSharpCompilation.GetSemanticModel(syntaxTree);
      foreach (InvocationExpressionSyntax invocationExpressionSyntax in syntaxTree.GetRoot(cancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>())
      {
        if (ReferencedEndpointLocator.MapTypeArgument(invocationExpressionSyntax, semanticModel, cancellationToken) is INamedTypeSymbol mappedNamedTypeSymbol)
          types.Add(mappedNamedTypeSymbol);
      }
    }

    foreach (INamedTypeSymbol namedTypeSymbol in types)
    {
      EndpointExtractionResult endpointExtractionResult = EndpointExtractor.Extract(namedTypeSymbol, cSharpCompilation, Location.None, cancellationToken);
      if (endpointExtractionResult.RouteDefinition is not null)
        AddRouteJsonTypes(endpointExtractionResult.RouteDefinition, jsonTypes, jsonMemberTypes);
    }
  }

  private void AddRouteJsonTypes(RouteDefinition routeDefinition, HashSet<string> jsonTypes, HashSet<string> jsonMemberTypes)
  {
    string? returnTypeName = HandlerInvokerEmitter.GetJsonResultType(routeDefinition.HandlerDefinition);
    if (returnTypeName is not null)
    {
      jsonTypes.Add(returnTypeName);
      Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON type from route: {returnTypeName}");
    }

    AddJsonMemberTypes(routeDefinition, jsonMemberTypes);
  }

  private void AddJsonMemberTypes(RouteDefinition routeDefinition, HashSet<string> jsonMemberTypes)
  {
    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      string? resolvedType = optionDefinition.ResolvedClrTypeName;
      if (!optionDefinition.IsJsonValue || string.IsNullOrEmpty(resolvedType))
        continue;

      string typeName = resolvedType.TrimEnd('?');
      if (jsonMemberTypes.Add(typeName))
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON member type: {typeName}");
      }
    }
  }

  private static bool HasContractAttribute(TypeDeclarationSyntax classTypeDeclarationSyntax)
  {
    return classTypeDeclarationSyntax.AttributeLists
      .SelectMany(attributeListSyntax => attributeListSyntax.Attributes)
      .Any(attributeSyntax =>
      {
        string name = attributeSyntax.Name.ToString();
        return name is "NuruRoute" or "NuruRouteAttribute" or "Operation" or "OperationAttribute"
          || name.EndsWith(".NuruRoute", StringComparison.Ordinal)
          || name.EndsWith(".NuruRouteAttribute", StringComparison.Ordinal)
          || name.EndsWith(".Operation", StringComparison.Ordinal)
          || name.EndsWith(".OperationAttribute", StringComparison.Ordinal);
      });
  }
}
