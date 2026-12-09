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
    InvocationExpressionSyntax withHandlerInvocation,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ArgumentListSyntax? args = withHandlerInvocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return null;

    ExpressionSyntax handlerExpression = args.Arguments[0].Expression;

    return handlerExpression switch
    {
      ParenthesizedLambdaExpressionSyntax lambda => ExtractFromLambda(lambda, semanticModel, cancellationToken),
      SimpleLambdaExpressionSyntax simpleLambda => ExtractFromSimpleLambda(simpleLambda, semanticModel, cancellationToken),
      AnonymousMethodExpressionSyntax anonymousMethod => ExtractFromAnonymousMethod(anonymousMethod, semanticModel, cancellationToken),
      IdentifierNameSyntax methodGroup => ExtractFromMethodGroup(methodGroup, semanticModel, cancellationToken),
      MemberAccessExpressionSyntax memberAccess => ExtractFromMemberAccess(memberAccess, semanticModel, cancellationToken),
      _ => CreateDefaultHandler()
    };
  }

  private static HandlerDefinition? ExtractFromLambda
  (
    ParenthesizedLambdaExpressionSyntax lambda,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<ParameterBinding>.Builder parameters = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    string? lambdaBodySource = null;
    bool isExpressionBody = false;

    if (lambda.Body is ExpressionSyntax expr)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(expr, semanticModel, cancellationToken).Trim();
      isExpressionBody = true;
    }
    else if (lambda.Body is BlockSyntax block)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(block, semanticModel, cancellationToken);
      isExpressionBody = false;
    }

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(lambda, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      HandlerDefinition baseDefinition = ExtractFromMethodSymbol(methodSymbol, semanticModel.Compilation);
      return baseDefinition with
      {
        LambdaBodySource = lambdaBodySource,
        IsExpressionBody = isExpressionBody
      };
    }

    foreach (RoslynParameterSyntax param in lambda.ParameterList.Parameters)
    {
      string paramName = param.Identifier.ValueText;
      string typeName = NormalizeTypeName(param.Type?.ToString() ?? "object");

      if (IsCancellationTokenType(typeName))
      {
        hasCancellationToken = true;
        parameters.Add(ParameterBinding.ForCancellationToken(paramName));
      }
      else if (IsServiceType(typeName))
      {
        requiresServiceProvider = true;
        parameters.Add(ParameterBinding.FromService(paramName, typeName));
      }
      else
      {
        parameters.Add(ParameterBinding.FromParameter(
          parameterName: paramName,
          typeName: typeName,
          segmentName: paramName.ToLowerInvariant(),
          isOptional: param.Default is not null,
          defaultValue: param.Default?.Value.ToString(),
          requiresConversion: typeName != "global::System.String"));
      }
    }

    bool isAsync = lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    HandlerReturnType returnType = isAsync ? HandlerReturnType.Task : HandlerReturnType.Void;

    if (lambda.Body is not null)
    {
      returnType = InferReturnType(lambda.Body, isAsync, semanticModel, cancellationToken);
    }

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: isExpressionBody,
      Parameters: parameters.ToImmutable(),
      ReturnType: returnType,
      IsAsync: isAsync,
      RequiresCancellationToken: hasCancellationToken,
      RequiresServiceProvider: requiresServiceProvider,
      HasAsyncModifier: isAsync);
  }

  private static HandlerDefinition? ExtractFromSimpleLambda
  (
    SimpleLambdaExpressionSyntax lambda,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    string? lambdaBodySource = null;
    bool isExpressionBody = false;

    if (lambda.Body is ExpressionSyntax expr)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(expr, semanticModel, cancellationToken).Trim();
      isExpressionBody = true;
    }
    else if (lambda.Body is BlockSyntax block)
    {
      lambdaBodySource = LambdaBodyQualifier.Qualify(block, semanticModel, cancellationToken);
      isExpressionBody = false;
    }

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(lambda, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      HandlerDefinition baseDefinition = ExtractFromMethodSymbol(methodSymbol, semanticModel.Compilation);
      return baseDefinition with
      {
        LambdaBodySource = lambdaBodySource,
        IsExpressionBody = isExpressionBody
      };
    }

    string paramName = lambda.Parameter.Identifier.ValueText;

    ImmutableArray<ParameterBinding> parameters =
    [
      ParameterBinding.FromParameter(
        parameterName: paramName,
        typeName: "global::System.Object",
        segmentName: paramName.ToLowerInvariant())
    ];

    bool isAsync = lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    HandlerReturnType returnType = isAsync ? HandlerReturnType.Task : HandlerReturnType.Void;

    if (lambda.Body is not null)
    {
      returnType = InferReturnType(lambda.Body, isAsync, semanticModel, cancellationToken);
    }

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: isExpressionBody,
      Parameters: parameters,
      ReturnType: returnType,
      IsAsync: isAsync,
      RequiresCancellationToken: false,
      RequiresServiceProvider: false,
      HasAsyncModifier: isAsync);
  }

  private static HandlerDefinition? ExtractFromAnonymousMethod
  (
    AnonymousMethodExpressionSyntax anonymousMethod,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<ParameterBinding>.Builder parameters = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    string? lambdaBodySource = anonymousMethod.Block is null
      ? null
      : LambdaBodyQualifier.Qualify(anonymousMethod.Block, semanticModel, cancellationToken);
    const bool IsExpressionBody = false;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(anonymousMethod, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      HandlerDefinition baseDefinition = ExtractFromMethodSymbol(methodSymbol, semanticModel.Compilation);
      return baseDefinition with
      {
        LambdaBodySource = lambdaBodySource,
        IsExpressionBody = IsExpressionBody
      };
    }

    if (anonymousMethod.ParameterList is not null)
    {
      foreach (RoslynParameterSyntax param in anonymousMethod.ParameterList.Parameters)
      {
        string paramName = param.Identifier.ValueText;
        string typeName = NormalizeTypeName(param.Type?.ToString() ?? "object");

        if (IsCancellationTokenType(typeName))
        {
          hasCancellationToken = true;
          parameters.Add(ParameterBinding.ForCancellationToken(paramName));
        }
        else if (IsServiceType(typeName))
        {
          requiresServiceProvider = true;
          parameters.Add(ParameterBinding.FromService(paramName, typeName));
        }
        else
        {
          parameters.Add(ParameterBinding.FromParameter(
            parameterName: paramName,
            typeName: typeName,
            segmentName: paramName.ToLowerInvariant(),
            isOptional: param.Default is not null,
            defaultValue: param.Default?.Value.ToString(),
            requiresConversion: typeName != "global::System.String"));
        }
      }
    }

    bool isAsync = anonymousMethod.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    HandlerReturnType returnType = isAsync ? HandlerReturnType.Task : HandlerReturnType.Void;

    if (anonymousMethod.Block is not null)
    {
      returnType = InferReturnType(anonymousMethod.Block, isAsync, semanticModel, cancellationToken);
    }

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: IsExpressionBody,
      Parameters: parameters.ToImmutable(),
      ReturnType: returnType,
      IsAsync: isAsync,
      RequiresCancellationToken: hasCancellationToken,
      RequiresServiceProvider: requiresServiceProvider,
      HasAsyncModifier: isAsync);
  }

  private static HandlerDefinition? ExtractFromMethodGroup
  (
    IdentifierNameSyntax methodGroup,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(methodGroup, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return ExtractFromMethodSymbolAsMethod(methodSymbol, semanticModel.Compilation);
    }

    if (symbolInfo.CandidateSymbols.Length > 0 &&
        symbolInfo.CandidateSymbols[0] is IMethodSymbol candidateMethod)
    {
      return ExtractFromMethodSymbolAsMethod(candidateMethod, semanticModel.Compilation);
    }

    return HandlerDefinition.ForDelegate(
      parameters: [],
      returnType: HandlerReturnType.Void,
      isAsync: false);
  }

  private static HandlerDefinition? ExtractFromMemberAccess
  (
    MemberAccessExpressionSyntax memberAccess,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(memberAccess, cancellationToken);

    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return ExtractFromMethodSymbolAsMethod(methodSymbol, semanticModel.Compilation);
    }

    if (symbolInfo.CandidateSymbols.Length > 0 &&
        symbolInfo.CandidateSymbols[0] is IMethodSymbol candidateMethod)
    {
      return ExtractFromMethodSymbolAsMethod(candidateMethod, semanticModel.Compilation);
    }

    return HandlerDefinition.ForDelegate(
      parameters: [],
      returnType: HandlerReturnType.Void,
      isAsync: false);
  }
}
