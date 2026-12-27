#region Purpose
// Decides whether generated startup should build real configuration sources.
#endregion

#region Design
// This syntax search enables configuration across the compilation because a constructor
// cannot always be tied to one builder. The model also checks each app's service, endpoint
// handler and behavior constructors, including those declared in referenced assemblies.
// A match is .AddConfiguration() on NuruAppBuilder, a constructor parameter of type
// IConfiguration, IConfigurationRoot, or IOptions<T> on any type, or such a parameter on
// a handler. Constructors count on any type because registered services, behaviors, and
// mediator-resolved types all receive the generated configuration root through them.
// Handler forms are a WithHandler delegate (lambda, anonymous method, or method group)
// and a nested Handler Handle method on a class that implements TimeWarp.Mediator
// IRequestHandler<,>. IOptionsSnapshot<T> and IOptionsMonitor<T> are not configuration
// setup signals. An unresolved AddConfiguration() call still matches: dropping sources
// while the call is unbound would hide appsettings and command-line overrides.
// - IsHandlerInterfaceName is a syntax-only pre-filter; TimeWarp.Mediator has one handler interface,
//   IRequestHandler<,>.
// - IsRequestHandlerInterface matches an unresolved interface (error type) by name so a broken reference does
//   not hide configuration use.
#endregion

namespace TimeWarp.Nuru.Generators;

using ParameterSyntax = Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax;
using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class AddConfigurationLocator
{
  private const string MethodName = "AddConfiguration";
  private const string WithHandlerMethodName = "WithHandler";
  private const string HandlerTypeName = "Handler";
  private const string HandleMethodName = "Handle";
  private const string ConfigurationNamespace = "Microsoft.Extensions.Configuration";
  private const string OptionsNamespace = "Microsoft.Extensions.Options";
  private const string MediatorNamespace = "TimeWarp.Mediator";
  private const string BuilderTypeName = "NuruAppBuilder";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is InvocationExpressionSyntax invocationExpressionSyntax &&
        invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      string name = memberAccessExpressionSyntax.Name.Identifier.ValueText;
      return name is MethodName or WithHandlerMethodName;
    }

    if (syntaxNode is ParameterSyntax parameterSyntax)
      return ParameterTypeMightBeConfiguration(parameterSyntax.Type);

    return false;
  }

  public static bool UsesConfiguration
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is InvocationExpressionSyntax invocationExpressionSyntax &&
        invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      string name = memberAccessExpressionSyntax.Name.Identifier.ValueText;
      if (name == MethodName)
        return IsAddConfigurationCall(generatorSyntaxContext, invocationExpressionSyntax, cancellationToken);

      if (name == WithHandlerMethodName)
        return WithHandlerUsesConfiguration(generatorSyntaxContext, invocationExpressionSyntax, cancellationToken);
    }

    if (generatorSyntaxContext.Node is ParameterSyntax parameterSyntax)
      return ParameterUsesConfiguration(generatorSyntaxContext, parameterSyntax, cancellationToken);

    return false;
  }

  private static bool IsAddConfigurationCall
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    InvocationExpressionSyntax invocationExpressionSyntax,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = generatorSyntaxContext.SemanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);
    if (IsNuruAddConfiguration(symbolInfo.Symbol))
      return true;

    foreach (ISymbol candidateSymbol in symbolInfo.CandidateSymbols)
    {
      if (IsNuruAddConfiguration(candidateSymbol))
        return true;
    }

    return symbolInfo.Symbol is null && symbolInfo.CandidateSymbols.IsEmpty;
  }

  private static bool IsNuruAddConfiguration(ISymbol? symbol)
  {
    if (symbol is not IMethodSymbol methodSymbol || methodSymbol.Name != MethodName)
      return false;

    for (INamedTypeSymbol? namedTypeSymbol = methodSymbol.ContainingType; namedTypeSymbol is not null; namedTypeSymbol = namedTypeSymbol.BaseType)
    {
      if (namedTypeSymbol.Name == BuilderTypeName)
        return true;
    }

    return false;
  }

  private static bool WithHandlerUsesConfiguration
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    InvocationExpressionSyntax invocationExpressionSyntax,
    CancellationToken cancellationToken
  )
  {
    if (invocationExpressionSyntax.ArgumentList.Arguments.Count == 0)
      return false;

    ExpressionSyntax expressionSyntax = UnwrapExpression(invocationExpressionSyntax.ArgumentList.Arguments[0].Expression);
    return ExpressionUsesConfiguration(generatorSyntaxContext.SemanticModel, expressionSyntax, cancellationToken);
  }

  private static bool ExpressionUsesConfiguration
  (
    SemanticModel semanticModel,
    ExpressionSyntax expressionSyntax,
    CancellationToken cancellationToken
  )
  {
    if (expressionSyntax is LambdaExpressionSyntax lambdaExpressionSyntax &&
        LambdaUsesConfiguration(semanticModel, lambdaExpressionSyntax, cancellationToken))
    {
      return true;
    }

    if (expressionSyntax is AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax &&
        AnonymousUsesConfiguration(semanticModel, anonymousMethodExpressionSyntax, cancellationToken))
    {
      return true;
    }

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(expressionSyntax, cancellationToken);
    if (SymbolUsesConfiguration(symbolInfo.Symbol))
      return true;

    foreach (ISymbol candidateSymbol in symbolInfo.CandidateSymbols)
    {
      if (SymbolUsesConfiguration(candidateSymbol))
        return true;
    }

    return false;
  }

  private static bool SymbolUsesConfiguration(ISymbol? symbol) =>
    symbol is IMethodSymbol methodSymbol && ParametersUseConfiguration(methodSymbol);

  private static bool ParametersUseConfiguration(IMethodSymbol methodSymbol)
  {
    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      if (IsConfigurationParameterType(parameterSymbol.Type))
        return true;
    }

    return false;
  }

  private static bool LambdaUsesConfiguration
  (
    SemanticModel semanticModel,
    LambdaExpressionSyntax lambdaExpressionSyntax,
    CancellationToken cancellationToken
  )
  {
    if (lambdaExpressionSyntax is SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax)
      return ParameterSymbolUsesConfiguration(semanticModel, simpleLambdaExpressionSyntax.Parameter, cancellationToken);

    if (lambdaExpressionSyntax is ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax)
    {
      foreach (ParameterSyntax parameterSyntax in parenthesizedLambdaExpressionSyntax.ParameterList.Parameters)
      {
        if (ParameterSymbolUsesConfiguration(semanticModel, parameterSyntax, cancellationToken))
          return true;
      }
    }

    return false;
  }

  private static bool AnonymousUsesConfiguration
  (
    SemanticModel semanticModel,
    AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax,
    CancellationToken cancellationToken
  )
  {
    if (anonymousMethodExpressionSyntax.ParameterList is null)
      return false;

    foreach (ParameterSyntax parameterSyntax in anonymousMethodExpressionSyntax.ParameterList.Parameters)
    {
      if (ParameterSymbolUsesConfiguration(semanticModel, parameterSyntax, cancellationToken))
        return true;
    }

    return false;
  }

  private static bool ParameterSymbolUsesConfiguration
  (
    SemanticModel semanticModel,
    ParameterSyntax parameterSyntax,
    CancellationToken cancellationToken
  )
  {
    if (semanticModel.GetDeclaredSymbol(parameterSyntax, cancellationToken) is IParameterSymbol parameterSymbol)
      return IsConfigurationParameterType(parameterSymbol.Type);

    return ParameterTypeMightBeConfiguration(parameterSyntax.Type);
  }

  private static bool ParameterUsesConfiguration
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    ParameterSyntax parameterSyntax,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(parameterSyntax, cancellationToken) is not IParameterSymbol parameterSymbol)
      return ParameterSyntaxUsesConfiguration(parameterSyntax);

    if (!IsConfigurationParameterType(parameterSymbol.Type))
      return false;

    if (parameterSymbol.ContainingSymbol is not IMethodSymbol methodSymbol)
      return false;

    if (methodSymbol.MethodKind == MethodKind.Constructor)
      return true;

    if (methodSymbol.Name != HandleMethodName)
      return false;

    return IsEndpointHandlerType(methodSymbol.ContainingType, cancellationToken);
  }

  private static bool ParameterSyntaxUsesConfiguration(ParameterSyntax parameterSyntax)
  {
    if (!ParameterTypeMightBeConfiguration(parameterSyntax.Type))
      return false;

    if (parameterSyntax.Parent is not ParameterListSyntax parameterListSyntax)
      return false;

    RoslynSyntaxNode? ownerSyntaxNode = parameterListSyntax.Parent;
    if (ownerSyntaxNode is ConstructorDeclarationSyntax or TypeDeclarationSyntax)
      return true;

    if (ownerSyntaxNode is not MethodDeclarationSyntax methodDeclarationSyntax || methodDeclarationSyntax.Identifier.ValueText != HandleMethodName)
      return false;

    if (methodDeclarationSyntax.Parent is not ClassDeclarationSyntax classDeclarationSyntax)
      return false;

    if (classDeclarationSyntax.Identifier.ValueText != HandlerTypeName)
      return false;

    return DeclaresHandlerInterface(classDeclarationSyntax);
  }

  private static bool IsEndpointHandlerType(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    if (namedTypeSymbol.Name != HandlerTypeName)
      return false;

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (IsRequestHandlerInterface(interfaceNamedTypeSymbol))
        return true;
    }

    foreach (SyntaxReference syntaxReference in namedTypeSymbol.DeclaringSyntaxReferences)
    {
      if (syntaxReference.GetSyntax(cancellationToken) is ClassDeclarationSyntax classDeclarationSyntax &&
          DeclaresHandlerInterface(classDeclarationSyntax))
      {
        return true;
      }
    }

    return false;
  }

  private static bool DeclaresHandlerInterface(ClassDeclarationSyntax classDeclarationSyntax)
  {
    if (classDeclarationSyntax.BaseList is null)
      return false;

    foreach (BaseTypeSyntax baseTypeSyntax in classDeclarationSyntax.BaseList.Types)
    {
      if (IsHandlerInterfaceName(SimpleTypeName(baseTypeSyntax.Type)))
        return true;
    }

    return false;
  }

  private static bool IsHandlerInterfaceName(string? name) =>
    name is "IRequestHandler";

  private static bool IsRequestHandlerInterface(INamedTypeSymbol interfaceNamedTypeSymbol) =>
    interfaceNamedTypeSymbol.Name == "IRequestHandler"
    && (interfaceNamedTypeSymbol.TypeKind == TypeKind.Error || IsNamespace(interfaceNamedTypeSymbol, MediatorNamespace));

  private static bool IsConfigurationParameterType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol namedTypeSymbol && namedTypeSymbol.IsGenericType)
    {
      INamedTypeSymbol definitionNamedTypeSymbol = namedTypeSymbol.OriginalDefinition;
      if (definitionNamedTypeSymbol.Arity == 1 &&
          definitionNamedTypeSymbol.Name == "IOptions" &&
          (IsNamespace(definitionNamedTypeSymbol, OptionsNamespace) || definitionNamedTypeSymbol.TypeKind == TypeKind.Error))
      {
        return true;
      }
    }

    if (typeSymbol.Name is "IConfiguration" or "IConfigurationRoot" &&
        (IsNamespace(typeSymbol, ConfigurationNamespace) || typeSymbol.TypeKind == TypeKind.Error))
    {
      return true;
    }

    return false;
  }

  private static bool IsNamespace(INamespaceOrTypeSymbol namespaceOrTypeSymbol, string namespaceName) =>
    namespaceOrTypeSymbol.ContainingNamespace?.ToDisplayString() == namespaceName;

  private static bool ParameterTypeMightBeConfiguration(TypeSyntax? typeSyntax)
  {
    string? name = SimpleTypeName(typeSyntax);
    return name is "IConfiguration" or "IConfigurationRoot" or "IOptions";
  }

  private static string? SimpleTypeName(TypeSyntax? typeSyntax)
  {
    while (typeSyntax is NullableTypeSyntax nullableTypeSyntax)
      typeSyntax = nullableTypeSyntax.ElementType;

    return typeSyntax switch
    {
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.ValueText,
      GenericNameSyntax genericNameSyntax => genericNameSyntax.Identifier.ValueText,
      QualifiedNameSyntax qualifiedNameSyntax => SimpleTypeName(qualifiedNameSyntax.Right),
      AliasQualifiedNameSyntax aliasQualifiedNameSyntax => SimpleTypeName(aliasQualifiedNameSyntax.Name),
      _ => null
    };
  }

  private static ExpressionSyntax UnwrapExpression(ExpressionSyntax expressionSyntax)
  {
    while (expressionSyntax is ParenthesizedExpressionSyntax parenthesizedExpressionSyntax)
      expressionSyntax = parenthesizedExpressionSyntax.Expression;

    return expressionSyntax;
  }
}
