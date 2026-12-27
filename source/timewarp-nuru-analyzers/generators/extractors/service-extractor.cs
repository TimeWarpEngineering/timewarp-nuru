#region Purpose
// Extracts service registration information from ConfigureServices() calls.
#endregion
#region Design
// A static extension call passes the collection explicitly, including in ILSpy output.
// Handles .ConfigureServices(services => { ... }) and .ConfigureServices(ConfigureServices) (method group),
// services registered via AddTransient, AddScoped, AddSingleton, AddSessionScoped, AddCommandScoped, TryAdd*,
// in-project AddX via syntax and referenced AddX via decompile. Also detects:
// - Factory delegates and supplied instances (NURU053)
// - Constructor dependencies of implementation types (NURU051)
// - Internal types (NURU054)
// - Opaque extension method calls (NURU052) after lowering fails
// - AddLogging calls, matched by method symbol: no delegate, lambda, or anonymous method
// - Multiple constructors (chooses one with most parameters)
// - Optional parameters with default values. String and char defaults are
//   SymbolDisplay.FormatLiteral so quotes, backslashes, and newlines compile.
//   Other primitives use SymbolDisplay.FormatPrimitive plus the C# type suffix
//   FormatPrimitive omits. Enum defaults are fully-qualified members.
// - FullyQualifiedFormat leaves memberOptions empty, so enum member fields are formatted separately to avoid
//   rendering a bare member name.
// - Lifetime Add*/TryAdd* calls are analyzed directly; other calls are lowered or recorded as opaque
//   extension methods (NURU052).
// - A method group's syntax tree may differ from the current one, so its own semantic model is fetched.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ServiceExtractor
{
  private static readonly HashSet<string> AnalyzableMethods =
  [
    "AddTransient",
    "AddScoped",
    "AddSingleton",
    "AddSessionScoped",
    "AddCommandScoped",
    "TryAddTransient",
    "TryAddScoped",
    "TryAddSingleton",
    "TryAddSessionScoped",
    "TryAddCommandScoped"
  ];

  private static readonly SymbolDisplayFormat FullyQualifiedMemberSymbolDisplayFormat = new
  (
    globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    memberOptions: SymbolDisplayMemberOptions.IncludeContainingType
  );

  public static ServiceExtractionResult Extract
  (
    InvocationExpressionSyntax configureServicesInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? argumentListSyntax = configureServicesInvocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return ServiceExtractionResult.EmptyServiceExtractionResult;

    ExpressionSyntax configureExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    if (configureExpressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return ExtractFromLambda(lambdaExpressionSyntax, semanticModel, cancellationToken);
    }

    if (configureExpressionSyntax is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      return ExtractFromMethodGroup(configureExpressionSyntax, semanticModel, cancellationToken);
    }

    return ServiceExtractionResult.EmptyServiceExtractionResult;
  }

  private static ServiceExtractionResult ExtractFromLambda
  (
    LambdaExpressionSyntax lambdaExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    return ExtractFromBody(lambdaExpressionSyntax.Body, semanticModel, cancellationToken);
  }

  private static ServiceExtractionResult ExtractFromMethodGroup
  (
    ExpressionSyntax methodGroupExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(methodGroupExpressionSyntax, cancellationToken);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
      return ServiceExtractionResult.EmptyServiceExtractionResult;

    SyntaxReference? syntaxReference = methodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
    if (syntaxReference is null)
      return ServiceExtractionResult.EmptyServiceExtractionResult;

    Microsoft.CodeAnalysis.SyntaxNode? methodSyntaxNode = syntaxReference.GetSyntax(cancellationToken);

    CSharpSyntaxNode? bodyCSharpSyntaxNode = methodSyntaxNode switch
    {
      MethodDeclarationSyntax methodDeclarationSyntax => (CSharpSyntaxNode?)methodDeclarationSyntax.Body ?? methodDeclarationSyntax.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunctionStatementSyntax => (CSharpSyntaxNode?)localFunctionStatementSyntax.Body ?? localFunctionStatementSyntax.ExpressionBody?.Expression,
      _ => null
    };

    if (bodyCSharpSyntaxNode is null)
      return ServiceExtractionResult.EmptyServiceExtractionResult;

    SemanticModel methodSemanticModel = semanticModel.ForNode(methodSyntaxNode);

    return ExtractFromBody(bodyCSharpSyntaxNode, methodSemanticModel, cancellationToken);
  }

  private static ServiceExtractionResult ExtractFromBody
  (
    CSharpSyntaxNode bodyCSharpSyntaxNode,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    List<ServiceDefinition> services = [];
    List<ExtensionMethodCall> extensionMethods = [];

    if (bodyCSharpSyntaxNode is ExpressionSyntax expressionSyntax)
    {
      ExtractFromExpression(expressionSyntax, semanticModel, services, extensionMethods, cancellationToken);
      return new ServiceExtractionResult([.. services], [.. extensionMethods], []);
    }

    if (bodyCSharpSyntaxNode is BlockSyntax blockSyntax)
    {
      foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
      {
        ExpressionSyntax? statementExpressionSyntax = statementSyntax switch
        {
          ExpressionStatementSyntax expressionStatementSyntax => expressionStatementSyntax.Expression,
          ReturnStatementSyntax returnStatementSyntax => returnStatementSyntax.Expression,
          _ => null
        };

        if (statementExpressionSyntax is not null)
          ExtractFromExpression(statementExpressionSyntax, semanticModel, services, extensionMethods, cancellationToken);
      }
    }

    return new ServiceExtractionResult([.. services], [.. extensionMethods], []);
  }

  private static void ExtractFromExpression
  (
    ExpressionSyntax expressionSyntax,
    SemanticModel semanticModel,
    List<ServiceDefinition> services,
    List<ExtensionMethodCall> extensionMethods,
    CancellationToken cancellationToken
  )
  {
    if (expressionSyntax is not InvocationExpressionSyntax)
      return;

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in ExtensionMethodLowerer.FlattenChain(expressionSyntax))
      ExtractFromInvocation(invocationExpressionSyntax, semanticModel, services, extensionMethods, cancellationToken);
  }

  private static void ExtractFromInvocation
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    List<ServiceDefinition> services,
    List<ExtensionMethodCall> extensionMethods,
    CancellationToken cancellationToken
  )
  {
    string? methodName = GetMethodName(invocationExpressionSyntax);
    if (methodName is null)
      return;

    if (ServiceRegistrationMethods.IsSpecialCased(methodName))
    {
      if (methodName == "AddHttpClient" && ExtractHttpClientConfiguration(invocationExpressionSyntax, semanticModel, cancellationToken) is not null)
        return;

      extensionMethods.Add(new ExtensionMethodCall(methodName, LocationInfo.CreateFrom(invocationExpressionSyntax.GetLocation())));
      return;
    }

    if (!AnalyzableMethods.Contains(methodName))
    {
      if (ExtensionMethodLowerer.TryLower(
        invocationExpressionSyntax,
        semanticModel,
        services,
        invocationExpressionSyntax.GetLocation(),
        cancellationToken,
        out ImmutableArray<ServiceDefinition> lowered))
      {
        services.AddRange(lowered);
        return;
      }

      extensionMethods.Add(new ExtensionMethodCall(methodName, LocationInfo.CreateFrom(invocationExpressionSyntax.GetLocation())));
      return;
    }

    if (!ServiceRegistrationMethods.TryGetLifetime(methodName, out ServiceLifetime serviceLifetime, out bool isTryAdd))
      return;

    ServiceRegistrationKind serviceRegistrationKind = GetRegistrationKind(invocationExpressionSyntax, semanticModel, cancellationToken);
    (ITypeSymbol? serviceTypeSymbol, ITypeSymbol? implementationTypeSymbol) =
      GetServiceTypesWithSymbol(invocationExpressionSyntax, semanticModel, cancellationToken);

    if (serviceTypeSymbol is null)
      return;

    string serviceTypeName = serviceTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string? implementationTypeName = implementationTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    if (isTryAdd && serviceRegistrationKind == ServiceRegistrationKind.Type && IsServiceTypeRegistered(services, serviceTypeName))
      return;

    ImmutableArray<string> constructorDeps = [];
    ImmutableArray<ConstructorParameter> constructorParams = [];
    bool isInternalType = false;

    if (implementationTypeSymbol is INamedTypeSymbol implementationNamedTypeSymbol && serviceRegistrationKind == ServiceRegistrationKind.Type)
    {
      constructorDeps = ExtractConstructorDependencies(implementationNamedTypeSymbol);
      constructorParams = ExtractConstructorParameters(implementationNamedTypeSymbol);
      isInternalType = IsInternalType(implementationNamedTypeSymbol, semanticModel.Compilation);
    }

    services.Add(new ServiceDefinition(
      ServiceTypeName: serviceTypeName,
      ImplementationTypeName: implementationTypeName ?? serviceTypeName,
      ServiceLifetime: serviceLifetime,
      ConstructorDependencyTypesEquatableArray: constructorDeps,
      ConstructorParametersEquatableArray: constructorParams,
      ServiceRegistrationKind: serviceRegistrationKind,
      IsInternalType: isInternalType,
      RegistrationLocationInfo: LocationInfo.CreateFrom(invocationExpressionSyntax.GetLocation())));
  }

  private static bool IsServiceTypeRegistered(List<ServiceDefinition> services, string serviceTypeName)
  {
    string normalized = serviceTypeName.StartsWith("global::", StringComparison.Ordinal)
      ? serviceTypeName[8..]
      : serviceTypeName;

    foreach (ServiceDefinition serviceDefinition in services)
    {
      string existing = serviceDefinition.ServiceTypeName.StartsWith("global::", StringComparison.Ordinal)
        ? serviceDefinition.ServiceTypeName[8..]
        : serviceDefinition.ServiceTypeName;
      if (string.Equals(existing, normalized, StringComparison.Ordinal))
        return true;
    }

    return false;
  }

  internal static ServiceRegistrationKind GetRegistrationKind
  (
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken,
    string? collectionParameterName = null
  )
  {
    foreach (ArgumentSyntax argumentSyntax in invocationExpressionSyntax.ArgumentList.Arguments)
    {
      if (argumentSyntax.Expression is TypeOfExpressionSyntax)
        continue;

      if (semanticModel.GetOperation(argumentSyntax, cancellationToken) is Microsoft.CodeAnalysis.Operations.IArgumentOperation argumentOperation)
      {
        if (argumentOperation.Parameter is { Ordinal: 0, ContainingSymbol: IMethodSymbol { IsExtensionMethod: true } })
          continue;

        if (argumentOperation.Parameter?.Type.TypeKind == TypeKind.Delegate)
          return ServiceRegistrationKind.Factory;
      }
      else if (argumentSyntax.Expression is IdentifierNameSyntax identifierNameSyntax
          && identifierNameSyntax.Identifier.Text == collectionParameterName)
      {
        continue;
      }

      return argumentSyntax.Expression is AnonymousFunctionExpressionSyntax
        ? ServiceRegistrationKind.Factory
        : ServiceRegistrationKind.Instance;
    }

    return ServiceRegistrationKind.Type;
  }
}
