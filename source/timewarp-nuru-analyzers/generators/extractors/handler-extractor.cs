#region Purpose
// Extracts handler information from lambda expressions and method groups (e.g. HandleDeploy) into a
// HandlerDefinition with parameters, return type, and async info.
#endregion

#region Design
// - Handler extraction prefers the method symbol for accurate parameter and return types while also capturing
//   the lambda body source.
// - A syntax-only fallback runs only for partial or uncompilable code, where classification falls back to the
//   string heuristic IsServiceType(string); valid code always resolves a symbol.
// - Parameter names use ValueText so an escaped identifier's leading @ is never stored.
// - Anonymous methods may omit the parameter list entirely (`delegate { ... }`) and always have block bodies.
// - A method group with no resolved Symbol uses CandidateSymbols; if still unresolved, a minimal handler is
//   created as a delegate, not a method.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynParameterSyntax = Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax;

internal static partial class HandlerExtractor
{
  public static HandlerDefinition? Extract
  (
    InvocationExpressionSyntax withHandlerInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? argumentListSyntax = withHandlerInvocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax handlerExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    return handlerExpressionSyntax switch
    {
      ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax => ExtractFromLambda(parenthesizedLambdaExpressionSyntax, semanticModel, cancellationToken),
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => ExtractFromSimpleLambda(simpleLambdaExpressionSyntax, semanticModel, cancellationToken),
      AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax => ExtractFromAnonymousMethod(anonymousMethodExpressionSyntax, semanticModel, cancellationToken),
      IdentifierNameSyntax methodGroupIdentifierNameSyntax => ExtractFromMethodGroup(methodGroupIdentifierNameSyntax, semanticModel, cancellationToken),
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => ExtractFromMemberAccess(memberAccessExpressionSyntax, semanticModel, cancellationToken),
      _ => CreateDefaultHandler()
    };
  }

  private static HandlerDefinition? ExtractFromLambda
  (
    ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<ParameterBinding>.Builder parametersBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    string? lambdaBodySource = null;
    bool isExpressionBody = false;

    if (parenthesizedLambdaExpressionSyntax.Body is ExpressionSyntax expressionSyntax)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(expressionSyntax, semanticModel, cancellationToken).Trim();
      isExpressionBody = true;
    }
    else if (parenthesizedLambdaExpressionSyntax.Body is BlockSyntax blockSyntax)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(blockSyntax, semanticModel, cancellationToken);
      isExpressionBody = false;
    }

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(parenthesizedLambdaExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      HandlerDefinition baseHandlerDefinition = ExtractFromMethodSymbol(methodSymbol, semanticModel.Compilation);
      return baseHandlerDefinition with
      {
        LambdaBodySource = lambdaBodySource,
        IsExpressionBody = isExpressionBody
      };
    }

    foreach (RoslynParameterSyntax parameterSyntax in parenthesizedLambdaExpressionSyntax.ParameterList.Parameters)
    {
      string paramName = parameterSyntax.Identifier.ValueText;
      string typeName = NormalizeTypeName(parameterSyntax.Type?.ToString() ?? "object");

      if (IsCancellationTokenType(typeName))
      {
        hasCancellationToken = true;
        parametersBuilder.Add(ParameterBinding.ForCancellationToken(paramName));
      }
      else if (IsServiceType(typeName))
      {
        requiresServiceProvider = true;
        parametersBuilder.Add(ParameterBinding.FromService(paramName, typeName));
      }
      else
      {
        parametersBuilder.Add(ParameterBinding.FromParameter(
          parameterName: paramName,
          typeName: typeName,
          segmentName: paramName.ToLowerInvariant(),
          isOptional: parameterSyntax.Default is not null,
          defaultValue: parameterSyntax.Default?.Value.ToString(),
          requiresConversion: typeName != "global::System.String"));
      }
    }

    bool isAsync = parenthesizedLambdaExpressionSyntax.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    HandlerReturnType handlerReturnType = isAsync ? HandlerReturnType.TaskHandlerReturnType : HandlerReturnType.VoidHandlerReturnType;

    if (parenthesizedLambdaExpressionSyntax.Body is not null)
    {
      handlerReturnType = InferReturnType(parenthesizedLambdaExpressionSyntax.Body, isAsync, semanticModel, cancellationToken);
    }

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: isExpressionBody,
      ParametersEquatableArray: parametersBuilder.ToImmutable(),
      HandlerReturnType: handlerReturnType,
      IsAsync: isAsync,
      RequiresCancellationToken: hasCancellationToken,
      RequiresServiceProvider: requiresServiceProvider,
      HasAsyncModifier: isAsync);
  }

  private static HandlerDefinition? ExtractFromSimpleLambda
  (
    SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    string? lambdaBodySource = null;
    bool isExpressionBody = false;

    if (simpleLambdaExpressionSyntax.Body is ExpressionSyntax expressionSyntax)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(expressionSyntax, semanticModel, cancellationToken).Trim();
      isExpressionBody = true;
    }
    else if (simpleLambdaExpressionSyntax.Body is BlockSyntax blockSyntax)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(blockSyntax, semanticModel, cancellationToken);
      isExpressionBody = false;
    }

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(simpleLambdaExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      HandlerDefinition baseHandlerDefinition = ExtractFromMethodSymbol(methodSymbol, semanticModel.Compilation);
      return baseHandlerDefinition with
      {
        LambdaBodySource = lambdaBodySource,
        IsExpressionBody = isExpressionBody
      };
    }

    string paramName = simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText;

    ImmutableArray<ParameterBinding> parameters =
    [
      ParameterBinding.FromParameter(
        parameterName: paramName,
        typeName: "global::System.Object",
        segmentName: paramName.ToLowerInvariant())
    ];

    bool isAsync = simpleLambdaExpressionSyntax.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    HandlerReturnType handlerReturnType = isAsync ? HandlerReturnType.TaskHandlerReturnType : HandlerReturnType.VoidHandlerReturnType;

    if (simpleLambdaExpressionSyntax.Body is not null)
    {
      handlerReturnType = InferReturnType(simpleLambdaExpressionSyntax.Body, isAsync, semanticModel, cancellationToken);
    }

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: isExpressionBody,
      ParametersEquatableArray: parameters,
      HandlerReturnType: handlerReturnType,
      IsAsync: isAsync,
      RequiresCancellationToken: false,
      RequiresServiceProvider: false,
      HasAsyncModifier: isAsync);
  }

  private static HandlerDefinition? ExtractFromAnonymousMethod
  (
    AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<ParameterBinding>.Builder parametersBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    string? lambdaBodySource = anonymousMethodExpressionSyntax.Block is null
      ? null
      : LambdaBodyQualifier.Qualify(anonymousMethodExpressionSyntax.Block, semanticModel, cancellationToken);
    const bool IsExpressionBody = false;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(anonymousMethodExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      HandlerDefinition baseHandlerDefinition = ExtractFromMethodSymbol(methodSymbol, semanticModel.Compilation);
      return baseHandlerDefinition with
      {
        LambdaBodySource = lambdaBodySource,
        IsExpressionBody = IsExpressionBody
      };
    }

    if (anonymousMethodExpressionSyntax.ParameterList is not null)
    {
      foreach (RoslynParameterSyntax parameterSyntax in anonymousMethodExpressionSyntax.ParameterList.Parameters)
      {
        string paramName = parameterSyntax.Identifier.ValueText;
        string typeName = NormalizeTypeName(parameterSyntax.Type?.ToString() ?? "object");

        if (IsCancellationTokenType(typeName))
        {
          hasCancellationToken = true;
          parametersBuilder.Add(ParameterBinding.ForCancellationToken(paramName));
        }
        else if (IsServiceType(typeName))
        {
          requiresServiceProvider = true;
          parametersBuilder.Add(ParameterBinding.FromService(paramName, typeName));
        }
        else
        {
          parametersBuilder.Add(ParameterBinding.FromParameter(
            parameterName: paramName,
            typeName: typeName,
            segmentName: paramName.ToLowerInvariant(),
            isOptional: parameterSyntax.Default is not null,
            defaultValue: parameterSyntax.Default?.Value.ToString(),
            requiresConversion: typeName != "global::System.String"));
        }
      }
    }

    bool isAsync = anonymousMethodExpressionSyntax.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    HandlerReturnType handlerReturnType = isAsync ? HandlerReturnType.TaskHandlerReturnType : HandlerReturnType.VoidHandlerReturnType;

    if (anonymousMethodExpressionSyntax.Block is not null)
    {
      handlerReturnType = InferReturnType(anonymousMethodExpressionSyntax.Block, isAsync, semanticModel, cancellationToken);
    }

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: IsExpressionBody,
      ParametersEquatableArray: parametersBuilder.ToImmutable(),
      HandlerReturnType: handlerReturnType,
      IsAsync: isAsync,
      RequiresCancellationToken: hasCancellationToken,
      RequiresServiceProvider: requiresServiceProvider,
      HasAsyncModifier: isAsync);
  }

  private static HandlerDefinition? ExtractFromMethodGroup
  (
    IdentifierNameSyntax methodGroupIdentifierNameSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(methodGroupIdentifierNameSyntax, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return ExtractFromMethodSymbolAsMethod(methodSymbol, semanticModel.Compilation);
    }

    if (symbolInfo.CandidateSymbols.Length > 0 &&
        symbolInfo.CandidateSymbols[0] is IMethodSymbol candidateMethodSymbol)
    {
      return ExtractFromMethodSymbolAsMethod(candidateMethodSymbol, semanticModel.Compilation);
    }

    return HandlerDefinition.ForDelegate(
      parametersEquatableArray: [],
      handlerReturnType: HandlerReturnType.VoidHandlerReturnType,
      isAsync: false);
  }

  private static HandlerDefinition? ExtractFromMemberAccess
  (
    MemberAccessExpressionSyntax memberAccessExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(memberAccessExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return ExtractFromMethodSymbolAsMethod(methodSymbol, semanticModel.Compilation);
    }

    if (symbolInfo.CandidateSymbols.Length > 0 &&
        symbolInfo.CandidateSymbols[0] is IMethodSymbol candidateMethodSymbol)
    {
      return ExtractFromMethodSymbolAsMethod(candidateMethodSymbol, semanticModel.Compilation);
    }

    return HandlerDefinition.ForDelegate(
      parametersEquatableArray: [],
      handlerReturnType: HandlerReturnType.VoidHandlerReturnType,
      isAsync: false);
  }
}
