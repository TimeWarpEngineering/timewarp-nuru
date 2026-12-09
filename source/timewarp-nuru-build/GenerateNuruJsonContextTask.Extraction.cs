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
    CompilationUnitSyntax root,
    SemanticModel semanticModel,
    HashSet<string> jsonTypes,
    HashSet<string> jsonMemberTypes,
    CancellationToken cancellationToken)
  {
    try
    {
      DslInterpreter interpreter = new(semanticModel, cancellationToken);
      IReadOnlyList<AppModel> models = interpreter.InterpretTopLevelStatements(root);

      foreach (AppModel model in models)
      {
        foreach (RouteDefinition route in model.RoutesEquatableArray)
        {
          string? returnTypeName = GetReturnTypeName(route.HandlerDefinition.HandlerReturnType);
          if (!string.IsNullOrEmpty(returnTypeName) && ShouldSerializeAsJson(returnTypeName))
          {
            jsonTypes.Add(returnTypeName);
            Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON type from delegate route: {returnTypeName}");
          }

          AddJsonMemberTypes(route, jsonMemberTypes);
        }
      }

      foreach (MethodDeclarationSyntax method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
      {
        if (method.Body is not null)
        {
          try
          {
            IReadOnlyList<AppModel> methodModels = interpreter.Interpret(method.Body);
            foreach (AppModel model in methodModels)
            {
              foreach (RouteDefinition route in model.RoutesEquatableArray)
              {
                AddJsonMemberTypes(route, jsonMemberTypes);
                string? returnTypeName = GetReturnTypeName(route.HandlerDefinition.HandlerReturnType);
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
    catch (Exception ex)
    {
      Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: DSL interpretation skipped: {ex.Message}");
    }
  }

  private void ExtractFromEndpoints(
    CompilationUnitSyntax root,
    SemanticModel semanticModel,
    HashSet<string> jsonTypes,
    HashSet<string> jsonMemberTypes,
    CancellationToken cancellationToken)
  {
    IEnumerable<TypeDeclarationSyntax> typeDeclarations = root
      .DescendantNodes()
      .OfType<TypeDeclarationSyntax>()
      .Where(static declaration => declaration is ClassDeclarationSyntax
        || (declaration is RecordDeclarationSyntax record
            && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword)))
      .Where(HasContractAttribute);

    foreach (TypeDeclarationSyntax classDecl in typeDeclarations)
    {
      try
      {
        EndpointExtractionResult result = EndpointExtractor.Extract(classDecl, semanticModel, cancellationToken);
        if (result.RouteDefinition is not null)
          AddEndpointJsonTypes(result.RouteDefinition, jsonTypes, jsonMemberTypes);
      }
      catch (Exception ex)
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to extract endpoint from {classDecl.Identifier}: {ex.Message}");
      }
    }
  }

  private void ExtractFromReferencedEndpoints(
    CSharpCompilation compilation,
    List<SyntaxTree> syntaxTrees,
    HashSet<string> jsonTypes,
    HashSet<string> jsonMemberTypes,
    CancellationToken cancellationToken)
  {
    HashSet<INamedTypeSymbol> types = [with(SymbolEqualityComparer.Default)];
    foreach ((INamedTypeSymbol type, Location _) in ReferencedEndpointLocator.FromAssemblyAttributes(compilation, cancellationToken))
      types.Add(type);

    foreach (SyntaxTree tree in syntaxTrees)
    {
      SemanticModel semanticModel = compilation.GetSemanticModel(tree);
      foreach (InvocationExpressionSyntax invocation in tree.GetRoot(cancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>())
      {
        if (ReferencedEndpointLocator.MapTypeArgument(invocation, semanticModel, cancellationToken) is INamedTypeSymbol type)
          types.Add(type);
      }
    }

    foreach (INamedTypeSymbol type in types)
    {
      try
      {
        EndpointExtractionResult result = EndpointExtractor.Extract(type, compilation, Location.None, cancellationToken);
        if (result.RouteDefinition is not null)
          AddEndpointJsonTypes(result.RouteDefinition, jsonTypes, jsonMemberTypes);
      }
      catch (Exception ex)
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to extract referenced endpoint {type.Name}: {ex.Message}");
      }
    }
  }

  private void AddEndpointJsonTypes(RouteDefinition route, HashSet<string> jsonTypes, HashSet<string> jsonMemberTypes)
  {
    string? returnTypeName = GetEndpointJsonTypeName(route.HandlerDefinition);
    if (!string.IsNullOrEmpty(returnTypeName) && ShouldSerializeAsJson(returnTypeName))
    {
      jsonTypes.Add(returnTypeName);
      Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON type from endpoint: {returnTypeName}");
    }

    AddJsonMemberTypes(route, jsonMemberTypes);
  }

  private void AddJsonMemberTypes(RouteDefinition route, HashSet<string> jsonMemberTypes)
  {
    foreach (OptionDefinition option in route.Options)
    {
      string? resolvedType = option.ResolvedClrTypeName;
      if (!option.IsJsonValue || string.IsNullOrEmpty(resolvedType))
        continue;

      string typeName = resolvedType.TrimEnd('?');
      if (jsonMemberTypes.Add(typeName))
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Found JSON member type: {typeName}");
      }
    }
  }

  private static string? GetReturnTypeName(HandlerReturnType returnType)
  {
    if (returnType.IsVoid)
      return null;

    if (returnType.ResultValueKind == ResultValueKind.Anonymous)
      return null;

    if (returnType.IsTask && returnType.UnwrappedTypeName is not null)
      return returnType.UnwrappedTypeName;

    if (!returnType.IsTask && returnType.FullTypeName != "void")
      return returnType.FullTypeName;

    return null;
  }

  private static string? GetEndpointJsonTypeName(HandlerDefinition handler)
  {
    if (handler.RendererTypeName is not null)
      return null;

    if (handler.ReturnsProblemPair)
      return handler.SuccessTypeName;

    return GetReturnTypeName(handler.HandlerReturnType);
  }

  private static bool HasContractAttribute(TypeDeclarationSyntax classDecl)
  {
    return classDecl.AttributeLists
      .SelectMany(al => al.Attributes)
      .Any(attr =>
      {
        string name = attr.Name.ToString();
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
