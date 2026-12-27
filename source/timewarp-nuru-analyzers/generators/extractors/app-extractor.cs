#region Purpose
// Main orchestrator extractor that builds AppModel from all DSL sources.
#endregion
#region Design
// Flow: take GeneratorSyntaxContext, find the containing block (method body) with the DSL code,
// interpret it semantically with DslInterpreter, and return the complete AppModel.
// DslInterpreter handles nested groups and fragmented code styles.
// - Usings the generator already emits by default are filtered out of the user usings to avoid duplicates.
// - Build() is the preferred entry: it starts from the app definition, so an app with several entry points is
//   extracted once.
// - When the Build() result is stored in a field, RunAsync/RunReplAsync calls on that field in other methods
//   of the type are merged in as intercept sites, without duplicates.
// - When a block yields several models, the one owning a call is matched by the intercept site's file path,
//   line and column.
// - Endpoint routes are appended after the fluent routes.
// - When no model is produced, diagnostics collected before the abort must be returned through Failure(), not
// Empty: the generator reports them from every result, and dropping them lets the app compile and then crash
//   at runtime with "RunAsync was not intercepted".
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static partial class AppExtractor
{
  private static readonly HashSet<string> DefaultUsings =
  [
    "System.Linq",
    "System.Net.Http",
    "System.Reflection",
    "System.Runtime.CompilerServices",
    "System.Text.Json",
    "System.Text.Json.Serialization",
    "System.Text.RegularExpressions",
    "System.Threading.Tasks",
    "Microsoft.Extensions.Configuration",
    "Microsoft.Extensions.Configuration.Json",
    "Microsoft.Extensions.Configuration.EnvironmentVariables",
    "Microsoft.Extensions.Configuration.UserSecrets",
    "TimeWarp.Nuru",
    "TimeWarp.Terminal"
  ];

  public static AppModel? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax runAsyncInvocationExpressionSyntax)
      return null;

    CompilationUnitSyntax? compilationUnitSyntax = FindCompilationUnit(runAsyncInvocationExpressionSyntax);
    if (compilationUnitSyntax is null)
      return null;

    DslInterpreter dslInterpreter = new(generatorSyntaxContext.SemanticModel, cancellationToken);
    IReadOnlyList<AppModel> models;

    BlockSyntax? blockSyntax = FindContainingBlock(runAsyncInvocationExpressionSyntax);
    if (blockSyntax is not null)
    {
      models = dslInterpreter.Interpret(blockSyntax);
    }
    else
    {
      models = dslInterpreter.InterpretTopLevelStatements(compilationUnitSyntax);
    }

    if (models.Count == 0)
      return null;

    ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnitSyntax, generatorSyntaxContext.SemanticModel, cancellationToken);

    if (models.Count == 1)
      return models[0] with { UserUsingsEquatableArray = userUsings };

    InterceptSiteModel? currentInterceptSiteModel = InterceptSiteExtractor.Extract(generatorSyntaxContext.SemanticModel, runAsyncInvocationExpressionSyntax);
    if (currentInterceptSiteModel is null)
      return models[0] with { UserUsingsEquatableArray = userUsings };

    foreach (AppModel appModel in models)
    {
      if (!appModel.InterceptSitesByMethodEquatableArray.TryGetSites("RunAsync", out EquatableArray<InterceptSiteModel> sitesEquatableArray))
        continue;

      foreach (InterceptSiteModel interceptSiteModel in sitesEquatableArray)
      {
        if (interceptSiteModel.FilePath == currentInterceptSiteModel.FilePath &&
            interceptSiteModel.Line == currentInterceptSiteModel.Line &&
            interceptSiteModel.Column == currentInterceptSiteModel.Column)
        {
          return appModel with { UserUsingsEquatableArray = userUsings };
        }
      }
    }

    return models[0] with { UserUsingsEquatableArray = userUsings };
  }

  public static AppModel? ExtractWithEndpoints
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    ImmutableArray<RouteDefinition> endpoints,
    CancellationToken cancellationToken
  )
  {
    AppModel? baseAppModel = Extract(generatorSyntaxContext, cancellationToken);
    if (baseAppModel is null)
      return null;

    if (endpoints.Length == 0)
      return baseAppModel;

    ImmutableArray<RouteDefinition> mergedRoutes = baseAppModel.RoutesEquatableArray.AddRange(endpoints);

    return baseAppModel with { RoutesEquatableArray = mergedRoutes };
  }

  public static ExtractionResult ExtractWithDiagnostics
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax runAsyncInvocationExpressionSyntax)
      return ExtractionResult.EmptyExtractionResult;

    CompilationUnitSyntax? compilationUnitSyntax = FindCompilationUnit(runAsyncInvocationExpressionSyntax);
    if (compilationUnitSyntax is null)
      return ExtractionResult.EmptyExtractionResult;

    DslInterpreter dslInterpreter = new(generatorSyntaxContext.SemanticModel, cancellationToken);
    ExtractionResult extractionResult = dslInterpreter.ExtractFromEntryPointCall(runAsyncInvocationExpressionSyntax, isReplCall: false);

    if (extractionResult.AppModel is not null)
    {
      ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnitSyntax, generatorSyntaxContext.SemanticModel, cancellationToken);
      AppModel withUsingsAppModel = extractionResult.AppModel with { UserUsingsEquatableArray = userUsings };
      return new ExtractionResult(withUsingsAppModel, extractionResult.Diagnostics);
    }

    return extractionResult;
  }

  public static ExtractionResult ExtractRunReplAsyncWithDiagnostics
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax runReplAsyncInvocationExpressionSyntax)
      return ExtractionResult.EmptyExtractionResult;

    CompilationUnitSyntax? compilationUnitSyntax = FindCompilationUnit(runReplAsyncInvocationExpressionSyntax);
    if (compilationUnitSyntax is null)
      return ExtractionResult.EmptyExtractionResult;

    DslInterpreter dslInterpreter = new(generatorSyntaxContext.SemanticModel, cancellationToken);
    ExtractionResult extractionResult = dslInterpreter.ExtractFromEntryPointCall(runReplAsyncInvocationExpressionSyntax, isReplCall: true);

    if (extractionResult.AppModel is not null)
    {
      ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnitSyntax, generatorSyntaxContext.SemanticModel, cancellationToken);
      AppModel withUsingsAppModel = extractionResult.AppModel with { UserUsingsEquatableArray = userUsings };
      return new ExtractionResult(withUsingsAppModel, extractionResult.Diagnostics);
    }

    return extractionResult;
  }

  public static ExtractionResult ExtractFromBuildCall
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax buildInvocationExpressionSyntax)
      return ExtractionResult.EmptyExtractionResult;

    return ExtractFromBuildCall(buildInvocationExpressionSyntax, generatorSyntaxContext.SemanticModel, cancellationToken);
  }

  internal static ExtractionResult ExtractFromBuildCall
  (
    InvocationExpressionSyntax buildInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (!BuildLocator.IsConfirmedBuildCall(buildInvocationExpressionSyntax, semanticModel, cancellationToken))
      return ExtractionResult.EmptyExtractionResult;

    CompilationUnitSyntax? compilationUnitSyntax = FindCompilationUnit(buildInvocationExpressionSyntax);
    if (compilationUnitSyntax is null)
      return ExtractionResult.EmptyExtractionResult;

    DslInterpreter dslInterpreter = new(semanticModel, cancellationToken);
    RoslynSyntaxNode? scopeSyntaxNode = (RoslynSyntaxNode?)FindContainingBlock(buildInvocationExpressionSyntax)
      ?? (IsInTopLevelStatement(buildInvocationExpressionSyntax) ? compilationUnitSyntax : null);
    ExtractionResult extractionResult = dslInterpreter.InterpretBuildCall(scopeSyntaxNode, buildInvocationExpressionSyntax);

    if (extractionResult.AppModel is not null)
    {
      ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnitSyntax, semanticModel, cancellationToken);
      string buildLocation = buildInvocationExpressionSyntax.GetLocation().GetLineSpan().ToString();

      EquatableArray<InterceptSiteGroup> interceptSitesEquatableArray = extractionResult.AppModel.InterceptSitesByMethodEquatableArray;
      IFieldSymbol? fieldSymbol = FindFieldAssignmentTarget(buildInvocationExpressionSyntax, semanticModel);

      List<Diagnostic> diagnostics = [.. extractionResult.Diagnostics];

      if (fieldSymbol is not null)
      {
        ImmutableArray<(string MethodName, InterceptSiteModel Site)> additionalSites =
          FindEntryPointCallsOnField(fieldSymbol, semanticModel, cancellationToken);

        Dictionary<string, List<InterceptSiteModel>> siteMap =
          interceptSitesEquatableArray.ToDictionary(interceptSiteGroup => interceptSiteGroup.MethodName, interceptSiteGroup => interceptSiteGroup.SitesEquatableArray.ToList());
        foreach ((string methodName, InterceptSiteModel interceptSiteModel) in additionalSites)
        {
          if (siteMap.TryGetValue(methodName, out List<InterceptSiteModel>? existingSites))
          {
            if (!existingSites.Any(eachInterceptSiteModel => eachInterceptSiteModel.FilePath == interceptSiteModel.FilePath && eachInterceptSiteModel.Line == interceptSiteModel.Line && eachInterceptSiteModel.Column == interceptSiteModel.Column))
            {
              existingSites.Add(interceptSiteModel);
            }
          }
          else
          {
            siteMap[methodName] = [interceptSiteModel];
          }
        }

        interceptSitesEquatableArray = [.. siteMap.Select(keyValuePair => new InterceptSiteGroup(keyValuePair.Key, [.. keyValuePair.Value]))];
      }

      AppModel withMetadataAppModel = extractionResult.AppModel with
      {
        UserUsingsEquatableArray = userUsings,
        BuildLocation = buildLocation,
        BuildFilePath = buildInvocationExpressionSyntax.SyntaxTree.FilePath,
        InterceptSitesByMethodEquatableArray = interceptSitesEquatableArray
      };
      return new ExtractionResult(withMetadataAppModel, [.. diagnostics]);
    }

    return ExtractionResult.Failure(extractionResult.Diagnostics);
  }

  private static IFieldSymbol? FindFieldAssignmentTarget(InvocationExpressionSyntax buildInvocationExpressionSyntax, SemanticModel semanticModel)
  {
    RoslynSyntaxNode? currentSyntaxNode = buildInvocationExpressionSyntax.Parent;
    while (currentSyntaxNode is not null)
    {
      if (currentSyntaxNode is AssignmentExpressionSyntax assignmentExpressionSyntax)
      {
        ISymbol? leftSymbol = semanticModel.GetSymbolInfo(assignmentExpressionSyntax.Left).Symbol;
        if (leftSymbol is IFieldSymbol fieldSymbol)
          return fieldSymbol;
        break;
      }

      if (currentSyntaxNode is StatementSyntax)
        break;

      currentSyntaxNode = currentSyntaxNode.Parent;
    }

    return null;
  }

  private static ImmutableArray<(string MethodName, InterceptSiteModel Site)> FindEntryPointCallsOnField(
    IFieldSymbol fieldSymbol,
    SemanticModel semanticModel,
    CancellationToken cancellationToken)
  {
    ImmutableArray<(string, InterceptSiteModel)>.Builder sitesBuilder = ImmutableArray.CreateBuilder<(string, InterceptSiteModel)>();

    INamedTypeSymbol? containingNamedTypeSymbol = fieldSymbol.ContainingType;
    if (containingNamedTypeSymbol is null)
      return [];

    foreach (SyntaxReference syntaxReference in containingNamedTypeSymbol.DeclaringSyntaxReferences)
    {
      RoslynSyntaxNode typeSyntaxNode = syntaxReference.GetSyntax(cancellationToken);
      SemanticModel declarationSemanticModel = semanticModel.ForNode(typeSyntaxNode);

      foreach (InvocationExpressionSyntax invocationExpressionSyntax in typeSyntaxNode.DescendantNodes().OfType<InvocationExpressionSyntax>())
      {
        if (!RunAsyncLocator.TryGetMemberCall(invocationExpressionSyntax, out SimpleNameSyntax simpleNameSyntax, out ExpressionSyntax receiverExpressionSyntax))
          continue;

        string methodName = simpleNameSyntax.Identifier.Text;
        if (methodName is not ("RunAsync" or "RunReplAsync"))
          continue;

        ISymbol? receiverSymbol = declarationSemanticModel.GetSymbolInfo(receiverExpressionSyntax, cancellationToken).Symbol;
        if (receiverSymbol is null || !SymbolEqualityComparer.Default.Equals(receiverSymbol, fieldSymbol))
          continue;

        InterceptSiteModel? interceptSiteModel = InterceptSiteExtractor.Extract(declarationSemanticModel, invocationExpressionSyntax);
        if (interceptSiteModel is not null)
        {
          sitesBuilder.Add((methodName, interceptSiteModel));
        }
      }
    }

    return sitesBuilder.ToImmutable();
  }

  public static ExtractionResult ExtractWithEndpointsAndDiagnostics
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    ImmutableArray<RouteDefinition> endpoints,
    CancellationToken cancellationToken
  )
  {
    ExtractionResult baseExtractionResult = ExtractWithDiagnostics(generatorSyntaxContext, cancellationToken);
    if (baseExtractionResult.AppModel is null)
      return baseExtractionResult;

    if (endpoints.Length == 0)
      return baseExtractionResult;

    ImmutableArray<RouteDefinition> mergedRoutes = baseExtractionResult.AppModel.RoutesEquatableArray.AddRange(endpoints);
    AppModel mergedAppModel = baseExtractionResult.AppModel with { RoutesEquatableArray = mergedRoutes };

    return new ExtractionResult(mergedAppModel, baseExtractionResult.Diagnostics);
  }
}
