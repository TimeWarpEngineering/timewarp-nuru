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
    ImmutableArray<ParameterBinding>.Builder parameters = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    foreach (IParameterSymbol param in methodSymbol.Parameters)
    {
      string typeName = param.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      if (IsCancellationTokenType(typeName))
      {
        hasCancellationToken = true;
        parameters.Add(ParameterBinding.ForCancellationToken(param.Name));
      }
      else if (IsServiceType(param.Type))
      {
        requiresServiceProvider = true;
        parameters.Add(CreateServiceBinding(param, typeName, compilation));
      }
      else
      {
        bool isOptional = param.IsOptional || param.NullableAnnotation == NullableAnnotation.Annotated;
        string? defaultValue = param.HasExplicitDefaultValue ? param.ExplicitDefaultValue?.ToString() : null;
        bool isEnumType = IsEnumBindableType(param.Type);

        parameters.Add(ParameterBinding.FromParameter(
          parameterName: param.Name,
          typeName: typeName,
          segmentName: param.Name.ToLowerInvariant(),
          isOptional: isOptional,
          defaultValue: defaultValue,
          requiresConversion: typeName != "global::System.String",
          isEnumType: isEnumType));
      }
    }

    HandlerReturnType returnType = GetReturnType(methodSymbol);
    bool isAsync = methodSymbol.IsAsync || returnType.IsTask;

    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: null,
      IsExpressionBody: true,
      Parameters: parameters.ToImmutable(),
      ReturnType: returnType,
      IsAsync: isAsync,
      RequiresCancellationToken: hasCancellationToken,
      RequiresServiceProvider: requiresServiceProvider,
      HasAsyncModifier: methodSymbol.IsAsync);
  }

  private static HandlerDefinition ExtractFromMethodSymbolAsMethod(IMethodSymbol methodSymbol, Compilation? compilation = null)
  {
    ImmutableArray<ParameterBinding>.Builder parameters = ImmutableArray.CreateBuilder<ParameterBinding>();
    bool hasCancellationToken = false;
    bool requiresServiceProvider = false;

    foreach (IParameterSymbol param in methodSymbol.Parameters)
    {
      string typeName = param.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      if (IsCancellationTokenType(typeName))
      {
        hasCancellationToken = true;
        parameters.Add(ParameterBinding.ForCancellationToken(param.Name));
      }
      else if (IsServiceType(param.Type))
      {
        requiresServiceProvider = true;
        parameters.Add(CreateServiceBinding(param, typeName, compilation));
      }
      else
      {
        bool isOptional = param.IsOptional || param.NullableAnnotation == NullableAnnotation.Annotated;
        string? defaultValue = param.HasExplicitDefaultValue ? param.ExplicitDefaultValue?.ToString() : null;
        bool isEnumType = IsEnumBindableType(param.Type);

        parameters.Add(ParameterBinding.FromParameter(
          parameterName: param.Name,
          typeName: typeName,
          segmentName: param.Name.ToLowerInvariant(),
          isOptional: isOptional,
          defaultValue: defaultValue,
          requiresConversion: typeName != "global::System.String",
          isEnumType: isEnumType));
      }
    }

    HandlerReturnType returnType = GetReturnType(methodSymbol);
    bool isAsync = methodSymbol.IsAsync || returnType.IsTask;

    string fullTypeName = methodSymbol.ContainingType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
      ?? "global::System.Object";

    return HandlerDefinition.ForMethod(
      fullTypeName: fullTypeName,
      methodName: methodSymbol.Name,
      parameters: parameters.ToImmutable(),
      returnType: returnType,
      isAsync: isAsync,
      requiresCancellationToken: hasCancellationToken,
      requiresServiceProvider: requiresServiceProvider);
  }

  private static HandlerReturnType GetReturnType(IMethodSymbol methodSymbol)
  {
    ITypeSymbol returnType = methodSymbol.ReturnType;
    string fullTypeName = returnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string shortTypeName = returnType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

    if (returnType.SpecialType == SpecialType.System_Void)
      return HandlerReturnType.Void;

    if (fullTypeName is "global::System.Threading.Tasks.Task"
        or "global::System.Threading.Tasks.ValueTask")
    {
      return HandlerReturnType.Task;
    }

    if (fullTypeName.StartsWith("global::System.Threading.Tasks.Task<", StringComparison.Ordinal) ||
        fullTypeName.StartsWith("global::System.Threading.Tasks.ValueTask<", StringComparison.Ordinal))
    {
      if (returnType is INamedTypeSymbol namedType && namedType.TypeArguments.Length == 1)
        return ValueReturnType(namedType.TypeArguments[0], isTask: true);

      return HandlerReturnType.Task;
    }

    return ValueReturnType(returnType, isTask: false);
  }

  private static HandlerReturnType ValueReturnType(ITypeSymbol valueType, bool isTask)
  {
    ResultValueKind valueKind = ResultValueKinds.Of(valueType);
    (string fullTypeName, string shortTypeName) = valueKind == ResultValueKind.Anonymous
      ? ("global::System.Object", "object")
      : (valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
         valueType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));

    return isTask
      ? HandlerReturnType.TaskOf(fullTypeName, shortTypeName, valueKind)
      : HandlerReturnType.Of(fullTypeName, shortTypeName, valueKind);
  }

  private static HandlerReturnType InferReturnType
  (
    CSharpSyntaxNode body,
    bool isAsync,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    if (body is ExpressionSyntax expression)
    {
      TypeInfo typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);
      if (typeInfo.Type is not null && typeInfo.Type.SpecialType != SpecialType.System_Void)
        return ValueReturnType(typeInfo.Type, isAsync);
    }

    if (body is BlockSyntax block)
    {
      ReturnStatementSyntax? returnStatement = block
        .DescendantNodes()
        .OfType<ReturnStatementSyntax>()
        .FirstOrDefault(r => r.Expression is not null);

      if (returnStatement?.Expression is not null)
      {
        TypeInfo typeInfo = semanticModel.GetTypeInfo(returnStatement.Expression, cancellationToken);
        if (typeInfo.Type is not null && typeInfo.Type.SpecialType != SpecialType.System_Void)
          return ValueReturnType(typeInfo.Type, isAsync);
      }
    }

    return isAsync ? HandlerReturnType.Task : HandlerReturnType.Void;
  }

  private static HandlerDefinition CreateDefaultHandler()
  {
    return HandlerDefinition.ForDelegate(
      parameters: [],
      returnType: HandlerReturnType.Void,
      isAsync: false);
  }
}
