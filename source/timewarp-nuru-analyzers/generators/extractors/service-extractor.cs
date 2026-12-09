#region Purpose
// Extracts service registration information from ConfigureServices() calls.
#endregion
#region Design
// Handles .ConfigureServices(services => { ... }) and .ConfigureServices(ConfigureServices) (method group),
// services registered via AddTransient, AddScoped, AddSingleton, AddSessionScoped, AddCommandScoped, TryAdd*,
// in-project AddX via syntax and referenced AddX via decompile. Also detects:
// - Factory delegate registrations (NURU053)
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

  private static readonly SymbolDisplayFormat FullyQualifiedMemberFormat = new
  (
    globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    memberOptions: SymbolDisplayMemberOptions.IncludeContainingType
  );

  public static ServiceExtractionResult Extract
  (
    InvocationExpressionSyntax configureServicesInvocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? args = configureServicesInvocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return ServiceExtractionResult.Empty;

    ExpressionSyntax configureExpression = args.Arguments[0].Expression;

    if (configureExpression is LambdaExpressionSyntax lambda)
    {
      return ExtractFromLambda(lambda, semanticModel, cancellationToken);
    }

    if (configureExpression is IdentifierNameSyntax or MemberAccessExpressionSyntax)
    {
      return ExtractFromMethodGroup(configureExpression, semanticModel, cancellationToken);
    }

    return ServiceExtractionResult.Empty;
  }

  private static ServiceExtractionResult ExtractFromLambda
  (
    LambdaExpressionSyntax lambda,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    return ExtractFromBody(lambda.Body, semanticModel, cancellationToken);
  }

  private static ServiceExtractionResult ExtractFromMethodGroup
  (
    ExpressionSyntax methodGroupExpression,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(methodGroupExpression, cancellationToken);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
      return ServiceExtractionResult.Empty;

    SyntaxReference? syntaxRef = methodSymbol.DeclaringSyntaxReferences.FirstOrDefault();
    if (syntaxRef is null)
      return ServiceExtractionResult.Empty;

    Microsoft.CodeAnalysis.SyntaxNode? methodSyntax = syntaxRef.GetSyntax(cancellationToken);

    CSharpSyntaxNode? body = methodSyntax switch
    {
      MethodDeclarationSyntax method => (CSharpSyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
      LocalFunctionStatementSyntax localFunc => (CSharpSyntaxNode?)localFunc.Body ?? localFunc.ExpressionBody?.Expression,
      _ => null
    };

    if (body is null)
      return ServiceExtractionResult.Empty;

    SemanticModel methodSemanticModel = methodSyntax.SyntaxTree == semanticModel.SyntaxTree
      ? semanticModel
      : semanticModel.Compilation.GetSemanticModel(methodSyntax.SyntaxTree);

    return ExtractFromBody(body, methodSemanticModel, cancellationToken);
  }

  private static ServiceExtractionResult ExtractFromBody
  (
    CSharpSyntaxNode body,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    List<ServiceDefinition> services = [];
    List<ExtensionMethodCall> extensionMethods = [];

    if (body is ExpressionSyntax expression)
    {
      ExtractFromExpression(expression, semanticModel, services, extensionMethods, cancellationToken);
      return new ServiceExtractionResult([.. services], [.. extensionMethods], []);
    }

    if (body is BlockSyntax block)
    {
      foreach (StatementSyntax statement in block.Statements)
      {
        ExpressionSyntax? statementExpression = statement switch
        {
          ExpressionStatementSyntax expressionStatement => expressionStatement.Expression,
          ReturnStatementSyntax returnStatement => returnStatement.Expression,
          _ => null
        };

        if (statementExpression is not null)
          ExtractFromExpression(statementExpression, semanticModel, services, extensionMethods, cancellationToken);
      }
    }

    return new ServiceExtractionResult([.. services], [.. extensionMethods], []);
  }

  private static void ExtractFromExpression
  (
    ExpressionSyntax expression,
    SemanticModel semanticModel,
    List<ServiceDefinition> services,
    List<ExtensionMethodCall> extensionMethods,
    CancellationToken cancellationToken
  )
  {
    if (expression is not InvocationExpressionSyntax)
      return;

    foreach (InvocationExpressionSyntax invocation in ExtensionMethodLowerer.FlattenChain(expression))
      ExtractFromInvocation(invocation, semanticModel, services, extensionMethods, cancellationToken);
  }

  private static void ExtractFromInvocation
  (
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel,
    List<ServiceDefinition> services,
    List<ExtensionMethodCall> extensionMethods,
    CancellationToken cancellationToken
  )
  {
    string? methodName = GetMethodName(invocation);
    if (methodName is null)
      return;

    if (ServiceRegistrationMethods.IsSpecialCased(methodName))
    {
      extensionMethods.Add(new ExtensionMethodCall(methodName, LocationInfo.CreateFrom(invocation.GetLocation())));
      return;
    }

    if (!AnalyzableMethods.Contains(methodName))
    {
      if (ExtensionMethodLowerer.TryLower(
        invocation,
        semanticModel,
        services,
        invocation.GetLocation(),
        cancellationToken,
        out ImmutableArray<ServiceDefinition> lowered))
      {
        services.AddRange(lowered);
        return;
      }

      extensionMethods.Add(new ExtensionMethodCall(methodName, LocationInfo.CreateFrom(invocation.GetLocation())));
      return;
    }

    if (!ServiceRegistrationMethods.TryGetLifetime(methodName, out ServiceLifetime lifetime, out bool isTryAdd))
      return;

    bool isFactoryRegistration = IsFactoryRegistration(invocation);

    (string? serviceTypeName, string? implementationTypeName, INamedTypeSymbol? implementationSymbol) =
      ExtractServiceTypesWithSymbol(invocation, semanticModel, cancellationToken);

    if (serviceTypeName is null)
      return;

    if (isTryAdd && !isFactoryRegistration && IsServiceTypeRegistered(services, serviceTypeName))
      return;

    ImmutableArray<string> constructorDeps = [];
    ImmutableArray<ConstructorParameter> constructorParams = [];
    bool isInternalType = false;

    if (implementationSymbol is not null && !isFactoryRegistration)
    {
      constructorDeps = ExtractConstructorDependencies(implementationSymbol);
      constructorParams = ExtractConstructorParameters(implementationSymbol);
      isInternalType = IsInternalType(implementationSymbol, semanticModel.Compilation);
    }

    services.Add(new ServiceDefinition(
      ServiceTypeName: serviceTypeName,
      ImplementationTypeName: implementationTypeName ?? serviceTypeName,
      Lifetime: lifetime,
      ConstructorDependencyTypes: constructorDeps,
      ConstructorParameters: constructorParams,
      IsFactoryRegistration: isFactoryRegistration,
      IsInternalType: isInternalType,
      RegistrationLocation: LocationInfo.CreateFrom(invocation.GetLocation())));
  }

  private static bool IsServiceTypeRegistered(List<ServiceDefinition> services, string serviceTypeName)
  {
    string normalized = serviceTypeName.StartsWith("global::", StringComparison.Ordinal)
      ? serviceTypeName[8..]
      : serviceTypeName;

    foreach (ServiceDefinition service in services)
    {
      string existing = service.ServiceTypeName.StartsWith("global::", StringComparison.Ordinal)
        ? service.ServiceTypeName[8..]
        : service.ServiceTypeName;
      if (string.Equals(existing, normalized, StringComparison.Ordinal))
        return true;
    }

    return false;
  }

  internal static bool IsFactoryDelegate(InvocationExpressionSyntax invocation)
    => IsFactoryRegistration(invocation);

  private static bool IsFactoryRegistration(InvocationExpressionSyntax invocation)
  {
    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args?.Arguments.Count > 0)
    {
      foreach (ArgumentSyntax arg in args.Arguments)
      {
        if (arg.Expression is LambdaExpressionSyntax or AnonymousFunctionExpressionSyntax)
          return true;
      }
    }

    return false;
  }
}
