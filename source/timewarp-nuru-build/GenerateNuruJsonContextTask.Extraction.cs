#region Purpose
// Route and endpoint JSON type extraction helpers of GenerateNuruJsonContextTask.
#endregion

#region Design
// Extraction goes through DslInterpreter and EndpointExtractor, the same code the source generator
// uses, so delegate routes, [NuruRoute] classes and referenced-assembly endpoints (opt-in via
// [assembly: NuruEndpointAssembly] or Map<T>()) resolve by one set of rules. Failures while
// extracting are logged at low importance and extraction continues, so one unreadable file does not
// lose the types found in others. ExtractFromDelegateRoutes also interprets method bodies, since DSL
// code can live in a method as well as in top-level statements. Return type names unwrap Task of T; a
// void result and an anonymous result register nothing (an anonymous type has no name typeof can use,
// and the invoker prints it through ToString()). For an endpoint, a problem pair writes only its
// success value, and a value with a renderer is never serialized. Only classes and record classes with
// NuruRoute or Operation (with or without a namespace prefix) are extracted. ShouldSerializeAsJson
// excludes what prints raw or as ISO 8601: Unit, string, numeric types, bool, char, Guid and the
// date and time types. Option members register only when they bind as one JSON value, with a trailing
// nullable mark removed. Referenced endpoints are found by the generator's own opt-ins: an
// assembly-level NuruEndpointAssembly attribute and the type argument of Map of T.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): The method-body loop in ExtractFromDelegateRoutes ends in a bare catch
//     that swallows every exception, while Execute's comment says unexpected extraction bugs must
//     not fall back silently. Is that loop meant to stay fail-soft for "method has no DSL",
//     or should it catch only the expected case and let real bugs fail the build?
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
    try
    {
      DslInterpreter dslInterpreter = new(semanticModel, cancellationToken);
      IReadOnlyList<AppModel> models = dslInterpreter.InterpretTopLevelStatements(rootCompilationUnitSyntax);

      foreach (AppModel appModel in models)
      {
        foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
        {
          string? returnTypeName = GetReturnTypeName(routeDefinition.HandlerDefinition.HandlerReturnType);
          if (!string.IsNullOrEmpty(returnTypeName) && ShouldSerializeAsJson(returnTypeName))
          {
            jsonTypes.Add(returnTypeName);
            Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON type from delegate route: {returnTypeName}");
          }

          AddJsonMemberTypes(routeDefinition, jsonMemberTypes);
        }
      }

      foreach (MethodDeclarationSyntax methodDeclarationSyntax in rootCompilationUnitSyntax.DescendantNodes().OfType<MethodDeclarationSyntax>())
      {
        if (methodDeclarationSyntax.Body is not null)
        {
          try
          {
            IReadOnlyList<AppModel> methodModels = dslInterpreter.Interpret(methodDeclarationSyntax.Body);
            foreach (AppModel methodAppModel in methodModels)
            {
              foreach (RouteDefinition routeDefinition in methodAppModel.RoutesEquatableArray)
              {
                AddJsonMemberTypes(routeDefinition, jsonMemberTypes);
                string? returnTypeName = GetReturnTypeName(routeDefinition.HandlerDefinition.HandlerReturnType);
                if (!string.IsNullOrEmpty(returnTypeName) && ShouldSerializeAsJson(returnTypeName))
                {
                  jsonTypes.Add(returnTypeName);
                  Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON type from delegate route in method: {returnTypeName}");
                }
              }
            }
          }
          catch
          {
          }
        }
      }
    }
    catch (Exception exception)
    {
      Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: DSL interpretation skipped: {exception.Message}");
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
      try
      {
        EndpointExtractionResult endpointExtractionResult = EndpointExtractor.Extract(classTypeDeclarationSyntax, semanticModel, cancellationToken);
        if (endpointExtractionResult.RouteDefinition is not null)
          AddEndpointJsonTypes(endpointExtractionResult.RouteDefinition, jsonTypes, jsonMemberTypes);
      }
      catch (Exception exception)
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to extract endpoint from {classTypeDeclarationSyntax.Identifier}: {exception.Message}");
      }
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
      try
      {
        EndpointExtractionResult endpointExtractionResult = EndpointExtractor.Extract(namedTypeSymbol, cSharpCompilation, Location.None, cancellationToken);
        if (endpointExtractionResult.RouteDefinition is not null)
          AddEndpointJsonTypes(endpointExtractionResult.RouteDefinition, jsonTypes, jsonMemberTypes);
      }
      catch (Exception exception)
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to extract referenced endpoint {namedTypeSymbol.Name}: {exception.Message}");
      }
    }
  }

  private void AddEndpointJsonTypes(RouteDefinition routeDefinition, HashSet<string> jsonTypes, HashSet<string> jsonMemberTypes)
  {
    string? returnTypeName = GetEndpointJsonTypeName(routeDefinition.HandlerDefinition);
    if (!string.IsNullOrEmpty(returnTypeName) && ShouldSerializeAsJson(returnTypeName))
    {
      jsonTypes.Add(returnTypeName);
      Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON type from endpoint: {returnTypeName}");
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

  private static string? GetReturnTypeName(HandlerReturnType handlerReturnType)
  {
    if (handlerReturnType.IsVoid)
      return null;

    if (handlerReturnType.ResultValueKind == ResultValueKind.Anonymous)
      return null;

    if (handlerReturnType.IsTask && handlerReturnType.UnwrappedTypeName is not null)
      return handlerReturnType.UnwrappedTypeName;

    if (!handlerReturnType.IsTask && handlerReturnType.FullTypeName != "void")
      return handlerReturnType.FullTypeName;

    return null;
  }

  private static string? GetEndpointJsonTypeName(HandlerDefinition handlerDefinition)
  {
    if (handlerDefinition.RendererTypeName is not null)
      return null;

    if (handlerDefinition.ReturnsProblemPair)
      return handlerDefinition.SuccessTypeName;

    return GetReturnTypeName(handlerDefinition.HandlerReturnType);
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

  private static bool ShouldSerializeAsJson(string typeName)
  {
    return typeName switch
    {
      "global::TimeWarp.Mediator.Unit" or "TimeWarp.Mediator.Unit" or "Unit" => false,

      "global::System.String" or "System.String" or "string" => false,

      "global::System.Int32" or "System.Int32" or "int" => false,
      "global::System.Int64" or "System.Int64" or "long" => false,
      "global::System.Int16" or "System.Int16" or "short" => false,
      "global::System.Byte" or "System.Byte" or "byte" => false,
      "global::System.SByte" or "System.SByte" or "sbyte" => false,
      "global::System.UInt32" or "System.UInt32" or "uint" => false,
      "global::System.UInt64" or "System.UInt64" or "ulong" => false,
      "global::System.UInt16" or "System.UInt16" or "ushort" => false,
      "global::System.Single" or "System.Single" or "float" => false,
      "global::System.Double" or "System.Double" or "double" => false,
      "global::System.Decimal" or "System.Decimal" or "decimal" => false,
      "global::System.Boolean" or "System.Boolean" or "bool" => false,
      "global::System.Char" or "System.Char" or "char" => false,

      "global::System.Guid" or "System.Guid" or "Guid" => false,

      "global::System.DateTime" or "System.DateTime" or "DateTime" => false,
      "global::System.DateTimeOffset" or "System.DateTimeOffset" or "DateTimeOffset" => false,
      "global::System.DateOnly" or "System.DateOnly" or "DateOnly" => false,
      "global::System.TimeOnly" or "System.TimeOnly" or "TimeOnly" => false,
      "global::System.TimeSpan" or "System.TimeSpan" or "TimeSpan" => false,

      _ => true
    };
  }
}
