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
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax runAsyncInvocation)
      return null;

    CompilationUnitSyntax? compilationUnit = FindCompilationUnit(runAsyncInvocation);
    if (compilationUnit is null)
      return null;

    DslInterpreter interpreter = new(context.SemanticModel, cancellationToken);
    IReadOnlyList<AppModel> models;

    BlockSyntax? block = FindContainingBlock(runAsyncInvocation);
    if (block is not null)
    {
      models = interpreter.Interpret(block);
    }
    else
    {
      models = interpreter.InterpretTopLevelStatements(compilationUnit);
    }

    if (models.Count == 0)
      return null;

    ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnit);

    if (models.Count == 1)
      return models[0] with { UserUsings = userUsings };

    InterceptSiteModel? currentSite = InterceptSiteExtractor.Extract(context.SemanticModel, runAsyncInvocation);
    if (currentSite is null)
      return models[0] with { UserUsings = userUsings };

    foreach (AppModel model in models)
    {
      if (!model.InterceptSitesByMethod.TryGetSites("RunAsync", out EquatableArray<InterceptSiteModel> sites))
        continue;

      foreach (InterceptSiteModel site in sites)
      {
        if (site.FilePath == currentSite.FilePath &&
            site.Line == currentSite.Line &&
            site.Column == currentSite.Column)
        {
          return model with { UserUsings = userUsings };
        }
      }
    }

    return models[0] with { UserUsings = userUsings };
  }

  public static AppModel? ExtractWithEndpoints
  (
    GeneratorSyntaxContext context,
    ImmutableArray<RouteDefinition> endpoints,
    CancellationToken cancellationToken
  )
  {
    AppModel? baseModel = Extract(context, cancellationToken);
    if (baseModel is null)
      return null;

    if (endpoints.Length == 0)
      return baseModel;

    ImmutableArray<RouteDefinition> mergedRoutes = baseModel.Routes.AddRange(endpoints);

    return baseModel with { Routes = mergedRoutes };
  }

  public static ExtractionResult ExtractWithDiagnostics
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax runAsyncInvocation)
      return ExtractionResult.Empty;

    CompilationUnitSyntax? compilationUnit = FindCompilationUnit(runAsyncInvocation);
    if (compilationUnit is null)
      return ExtractionResult.Empty;

    DslInterpreter interpreter = new(context.SemanticModel, cancellationToken);
    ExtractionResult result = interpreter.ExtractFromEntryPointCall(runAsyncInvocation, isReplCall: false);

    if (result.Model is not null)
    {
      ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnit);
      AppModel modelWithUsings = result.Model with { UserUsings = userUsings };
      return new ExtractionResult(modelWithUsings, result.Diagnostics);
    }

    return result;
  }

  public static ExtractionResult ExtractRunReplAsyncWithDiagnostics
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax runReplAsyncInvocation)
      return ExtractionResult.Empty;

    CompilationUnitSyntax? compilationUnit = FindCompilationUnit(runReplAsyncInvocation);
    if (compilationUnit is null)
      return ExtractionResult.Empty;

    DslInterpreter interpreter = new(context.SemanticModel, cancellationToken);
    ExtractionResult result = interpreter.ExtractFromEntryPointCall(runReplAsyncInvocation, isReplCall: true);

    if (result.Model is not null)
    {
      ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnit);
      AppModel modelWithUsings = result.Model with { UserUsings = userUsings };
      return new ExtractionResult(modelWithUsings, result.Diagnostics);
    }

    return result;
  }

  public static ExtractionResult ExtractFromBuildCall
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax buildInvocation)
      return ExtractionResult.Empty;

    if (!BuildLocator.IsConfirmedBuildCall(buildInvocation, context.SemanticModel, cancellationToken))
      return ExtractionResult.Empty;

    CompilationUnitSyntax? compilationUnit = FindCompilationUnit(buildInvocation);
    if (compilationUnit is null)
      return ExtractionResult.Empty;

    DslInterpreter interpreter = new(context.SemanticModel, cancellationToken);
    RoslynSyntaxNode? scope = (RoslynSyntaxNode?)FindContainingBlock(buildInvocation)
      ?? (IsInTopLevelStatement(buildInvocation) ? compilationUnit : null);
    ExtractionResult result = interpreter.InterpretBuildCall(scope, buildInvocation);

    if (result.Model is not null)
    {
      ImmutableArray<string> userUsings = ExtractUserUsings(compilationUnit);
      string buildLocation = buildInvocation.GetLocation().GetLineSpan().ToString();

      EquatableArray<InterceptSiteGroup> interceptSites = result.Model.InterceptSitesByMethod;
      IFieldSymbol? fieldSymbol = FindFieldAssignmentTarget(buildInvocation, context.SemanticModel);

      List<Diagnostic> diagnostics = [.. result.Diagnostics];

      if (fieldSymbol is not null)
      {
        ImmutableArray<(string MethodName, InterceptSiteModel Site)> additionalSites =
          FindEntryPointCallsOnField(fieldSymbol, context.SemanticModel, cancellationToken);

        Dictionary<string, List<InterceptSiteModel>> siteMap =
          interceptSites.ToDictionary(g => g.MethodName, g => g.Sites.ToList());
        foreach ((string methodName, InterceptSiteModel site) in additionalSites)
        {
          if (siteMap.TryGetValue(methodName, out List<InterceptSiteModel>? existingSites))
          {
            if (!existingSites.Any(s => s.FilePath == site.FilePath && s.Line == site.Line && s.Column == site.Column))
            {
              existingSites.Add(site);
            }
          }
          else
          {
            siteMap[methodName] = [site];
          }
        }

        interceptSites = [.. siteMap.Select(kvp => new InterceptSiteGroup(kvp.Key, [.. kvp.Value]))];
      }

      AppModel modelWithMetadata = result.Model with
      {
        UserUsings = userUsings,
        BuildLocation = buildLocation,
        BuildFilePath = buildInvocation.SyntaxTree.FilePath,
        InterceptSitesByMethod = interceptSites
      };
      return new ExtractionResult(modelWithMetadata, [.. diagnostics]);
    }

    return ExtractionResult.Failure(result.Diagnostics);
  }

  private static IFieldSymbol? FindFieldAssignmentTarget(InvocationExpressionSyntax buildInvocation, SemanticModel semanticModel)
  {
    RoslynSyntaxNode? current = buildInvocation.Parent;
    while (current is not null)
    {
      if (current is AssignmentExpressionSyntax assignment)
      {
        ISymbol? leftSymbol = semanticModel.GetSymbolInfo(assignment.Left).Symbol;
        if (leftSymbol is IFieldSymbol fieldSymbol)
          return fieldSymbol;
        break;
      }

      if (current is StatementSyntax)
        break;

      current = current.Parent;
    }

    return null;
  }

  private static ImmutableArray<(string MethodName, InterceptSiteModel Site)> FindEntryPointCallsOnField(
    IFieldSymbol field,
    SemanticModel semanticModel,
    CancellationToken cancellationToken)
  {
    ImmutableArray<(string, InterceptSiteModel)>.Builder sites = ImmutableArray.CreateBuilder<(string, InterceptSiteModel)>();

    INamedTypeSymbol? containingType = field.ContainingType;
    if (containingType is null)
      return [];

    foreach (SyntaxReference syntaxRef in containingType.DeclaringSyntaxReferences)
    {
      RoslynSyntaxNode typeSyntax = syntaxRef.GetSyntax(cancellationToken);

      foreach (InvocationExpressionSyntax invocation in typeSyntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
      {
        if (!RunAsyncLocator.TryGetMemberCall(invocation, out SimpleNameSyntax name, out ExpressionSyntax receiver))
          continue;

        string methodName = name.Identifier.Text;
        if (methodName is not ("RunAsync" or "RunReplAsync"))
          continue;

        ISymbol? receiverSymbol = semanticModel.GetSymbolInfo(receiver, cancellationToken).Symbol;
        if (receiverSymbol is null || !SymbolEqualityComparer.Default.Equals(receiverSymbol, field))
          continue;

        InterceptSiteModel? site = InterceptSiteExtractor.Extract(semanticModel, invocation);
        if (site is not null)
        {
          sites.Add((methodName, site));
        }
      }
    }

    return sites.ToImmutable();
  }

  public static ExtractionResult ExtractWithEndpointsAndDiagnostics
  (
    GeneratorSyntaxContext context,
    ImmutableArray<RouteDefinition> endpoints,
    CancellationToken cancellationToken
  )
  {
    ExtractionResult baseResult = ExtractWithDiagnostics(context, cancellationToken);
    if (baseResult.Model is null)
      return baseResult;

    if (endpoints.Length == 0)
      return baseResult;

    ImmutableArray<RouteDefinition> mergedRoutes = baseResult.Model.Routes.AddRange(endpoints);
    AppModel mergedModel = baseResult.Model with { Routes = mergedRoutes };

    return new ExtractionResult(mergedModel, baseResult.Diagnostics);
  }
}
