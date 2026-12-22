#region Purpose
// Handler extraction from method symbols and return type inference (HandlerExtractor partial).
#endregion

#region Design
// - A result type that is or contains an anonymous type is named `object`, because generated code cannot name
//   it; its ResultValueKind.Anonymous kind prints it through ToString().
// - Lambda return type inference uses the expression body, or the first return statement with an expression
//   in a block body.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class HandlerExtractor
{
  private static HandlerDefinition ExtractFromMethodSymbol(IMethodSymbol methodSymbol, Compilation? compilation = null)
  {
    ImmutableArray<ParameterBinding>.Builder parametersBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      string typeName = parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      if (IsCancellationTokenType(typeName))
      {
        hasCancellationToken = true;
        parametersBuilder.Add(ParameterBinding.ForCancellationToken(parameterSymbol.Name));
      }
      else if (IsServiceType(parameterSymbol.Type))
      {
        requiresServiceProvider = true;
        parametersBuilder.Add(CreateServiceBinding(parameterSymbol, typeName, compilation));
      }
      else
      {
        bool isOptional = parameterSymbol.IsOptional || parameterSymbol.NullableAnnotation == NullableAnnotation.Annotated;
        string? defaultValue = parameterSymbol.HasExplicitDefaultValue ? parameterSymbol.ExplicitDefaultValue?.ToString() : null;
        bool isEnumType = IsEnumBindableType(parameterSymbol.Type);

        parametersBuilder.Add(ParameterBinding.FromParameter(
          parameterName: parameterSymbol.Name,
          typeName: typeName,
          segmentName: parameterSymbol.Name.ToLowerInvariant(),
          isOptional: isOptional,
          defaultValue: defaultValue,
          requiresConversion: typeName != "global::System.String",
          isEnumType: isEnumType));
      }
    }

    HandlerReturnType handlerReturnType = GetReturnType(methodSymbol);
    bool isAsync = methodSymbol.IsAsync || handlerReturnType.IsTask;

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: null,
      IsExpressionBody: true,
      ParametersEquatableArray: parametersBuilder.ToImmutable(),
      HandlerReturnType: handlerReturnType,
      IsAsync: isAsync,
      RequiresCancellationToken: hasCancellationToken,
      RequiresServiceProvider: requiresServiceProvider,
      HasAsyncModifier: methodSymbol.IsAsync);
  }

  private static HandlerDefinition ExtractFromMethodSymbolAsMethod(IMethodSymbol methodSymbol, Compilation? compilation = null)
  {
    ImmutableArray<ParameterBinding>.Builder parametersBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      string typeName = parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      if (IsCancellationTokenType(typeName))
      {
        hasCancellationToken = true;
        parametersBuilder.Add(ParameterBinding.ForCancellationToken(parameterSymbol.Name));
      }
      else if (IsServiceType(parameterSymbol.Type))
      {
        requiresServiceProvider = true;
        parametersBuilder.Add(CreateServiceBinding(parameterSymbol, typeName, compilation));
      }
      else
      {
        bool isOptional = parameterSymbol.IsOptional || parameterSymbol.NullableAnnotation == NullableAnnotation.Annotated;
        string? defaultValue = parameterSymbol.HasExplicitDefaultValue ? parameterSymbol.ExplicitDefaultValue?.ToString() : null;
        bool isEnumType = IsEnumBindableType(parameterSymbol.Type);

        parametersBuilder.Add(ParameterBinding.FromParameter(
          parameterName: parameterSymbol.Name,
          typeName: typeName,
          segmentName: parameterSymbol.Name.ToLowerInvariant(),
          isOptional: isOptional,
          defaultValue: defaultValue,
          requiresConversion: typeName != "global::System.String",
          isEnumType: isEnumType));
      }
    }

    HandlerReturnType handlerReturnType = GetReturnType(methodSymbol);
    bool isAsync = methodSymbol.IsAsync || handlerReturnType.IsTask;

    string fullTypeName = methodSymbol.ContainingType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
      ?? "global::System.Object";

    return HandlerDefinition.ForMethod(
      fullTypeName: fullTypeName,
      methodName: methodSymbol.Name,
      parametersEquatableArray: parametersBuilder.ToImmutable(),
      handlerReturnType: handlerReturnType,
      isAsync: isAsync,
      requiresCancellationToken: hasCancellationToken,
      requiresServiceProvider: requiresServiceProvider);
  }

  private static HandlerReturnType GetReturnType(IMethodSymbol methodSymbol)
  {
    ITypeSymbol returnTypeSymbol = methodSymbol.ReturnType;
    string fullTypeName = returnTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string shortTypeName = returnTypeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

    if (returnTypeSymbol.SpecialType == SpecialType.System_Void)
      return HandlerReturnType.VoidHandlerReturnType;

    if (fullTypeName is "global::System.Threading.Tasks.Task"
        or "global::System.Threading.Tasks.ValueTask")
    {
      return HandlerReturnType.TaskHandlerReturnType;
    }

    if (fullTypeName.StartsWith("global::System.Threading.Tasks.Task<", StringComparison.Ordinal) ||
        fullTypeName.StartsWith("global::System.Threading.Tasks.ValueTask<", StringComparison.Ordinal))
    {
      if (returnTypeSymbol is INamedTypeSymbol namedTypeSymbol && namedTypeSymbol.TypeArguments.Length == 1)
        return ValueReturnType(namedTypeSymbol.TypeArguments[0], isTask: true);

      return HandlerReturnType.TaskHandlerReturnType;
    }

    return ValueReturnType(returnTypeSymbol, isTask: false);
  }

  private static HandlerReturnType ValueReturnType(ITypeSymbol valueTypeSymbol, bool isTask)
  {
    ResultValueKind resultValueKind = ResultValueKinds.Of(valueTypeSymbol);
    (string fullTypeName, string shortTypeName) = resultValueKind == ResultValueKind.Anonymous
      ? ("global::System.Object", "object")
      : (valueTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
         valueTypeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));

    return isTask
      ? HandlerReturnType.TaskOf(fullTypeName, shortTypeName, resultValueKind)
      : HandlerReturnType.Of(fullTypeName, shortTypeName, resultValueKind);
  }

  private static HandlerReturnType InferReturnType
  (
    CSharpSyntaxNode bodyCSharpSyntaxNode,
    bool isAsync,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (bodyCSharpSyntaxNode is ExpressionSyntax expressionSyntax)
    {
      TypeInfo typeInfo = semanticModel.GetTypeInfo(expressionSyntax, cancellationToken);
      if (typeInfo.Type is not null && typeInfo.Type.SpecialType != SpecialType.System_Void)
        return ValueReturnType(typeInfo.Type, isAsync);
    }

    if (bodyCSharpSyntaxNode is BlockSyntax blockSyntax)
    {
      ReturnStatementSyntax? returnStatementSyntax = blockSyntax
        .DescendantNodes()
        .OfType<ReturnStatementSyntax>()
        .FirstOrDefault(eachReturnStatementSyntax => eachReturnStatementSyntax.Expression is not null);

      if (returnStatementSyntax?.Expression is not null)
      {
        TypeInfo typeInfo = semanticModel.GetTypeInfo(returnStatementSyntax.Expression, cancellationToken);
        if (typeInfo.Type is not null && typeInfo.Type.SpecialType != SpecialType.System_Void)
          return ValueReturnType(typeInfo.Type, isAsync);
      }
    }

    return isAsync ? HandlerReturnType.TaskHandlerReturnType : HandlerReturnType.VoidHandlerReturnType;
  }

  private static HandlerDefinition CreateDefaultHandler()
  {
    return HandlerDefinition.ForDelegate(
      parametersEquatableArray: [],
      handlerReturnType: HandlerReturnType.VoidHandlerReturnType,
      isAsync: false);
  }
}
