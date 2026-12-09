#region Purpose
// Behavior, terminal, telemetry, and type converter dispatch handlers for the DSL interpreter.
#endregion

#region Design
// - Dispatchers turn a builder call into an IIrAppBuilder call. UseTelemetry hands its lambda to
//   TelemetryOptionsExtractor with CollectedDiagnostics, so an option the generator cannot read reports
//   NURU_T001 / NURU_T002 instead of being dropped in silence.
// - AddTypeConverter reads ConstraintAlias and TargetType from the converter source
//   (dsl-interpreter.converters.cs): a namespaced target type is emitted fully qualified instead of guessed
//   from the converter name, and `{at:point}` matches the converter whose ConstraintAlias is "point". A
//   generic converter such as EnumTypeConverter<Environment> takes its first type argument as the target
//   type.
// - AddTypeConverter resolves the converter type with GetSymbolInfo, then GetTypeInfo; TypeKind.Error means
//   unresolved. Failing both is a genuine generator error, never an unqualified or broken name.
// - If AddTypeConverter's type cannot be extracted, a warning is logged and interpretation continues; the
//   route then fails to match the custom type constraint.
// - AddBehavior's nested State class counts only when it inherits from BehaviorContext; otherwise it is
//   ignored.
// - Filter type extraction throws when a behavior implements more than one INuruBehavior<T>; a non-generic
//   INuruBehavior or none yields a null filter.
// - UseTerminal is a no-op because the terminal is runtime only.
// - UseMicrosoftDependencyInjection switches to runtime DI instead of source-generated static instantiation;
//   UseDirectInvoke means nested handlers are invoked directly and the mediator container is not required.
// - UseVerbatimRendererOutput writes renderer text with Write, so no newline is added.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  private object? DispatchAddBehavior(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException(
        $"AddBehavior() must be called on an app builder. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
    {
      throw new InvalidOperationException(
        $"AddBehavior() requires a type argument. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    ExpressionSyntax argExpression = args.Arguments[0].Expression;
    if (argExpression is TypeOfExpressionSyntax typeofExpr)
    {
      ITypeSymbol? behaviorType = TypeSyntaxResolver.ResolveType(SemanticModel, typeofExpr.Type, CancellationToken);
      if (behaviorType is INamedTypeSymbol namedType)
      {
        string typeName = namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        ImmutableArray<ParameterBinding> constructorDeps = ExtractBehaviorConstructorDependencies(namedType);

        string? stateTypeName = FindNestedStateClass(namedType);

        string? filterTypeName = ExtractBehaviorFilterType(namedType, invocation);

        BehaviorDefinition behavior = filterTypeName is not null
          ? BehaviorDefinition.ForFilter(
              typeName,
              filterTypeName,
              order: 0,
              constructorDependencies: constructorDeps,
              stateTypeName: stateTypeName)
          : BehaviorDefinition.ForAll(
              typeName,
              order: 0,
              constructorDependencies: constructorDeps,
              stateTypeName: stateTypeName);

        return appBuilder.AddBehavior(behavior);
      }
    }

    return appBuilder;
  }

  private static string? ExtractBehaviorFilterType(INamedTypeSymbol behaviorType, InvocationExpressionSyntax invocation)
  {
    List<string> filterTypes = [];

    foreach (INamedTypeSymbol iface in behaviorType.AllInterfaces)
    {
      if (iface.IsGenericType &&
          iface.Name == "INuruBehavior" &&
          iface.ContainingNamespace.ToDisplayString() == "TimeWarp.Nuru" &&
          iface.TypeArguments.Length == 1)
      {
        string filterTypeName = iface.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        filterTypes.Add(filterTypeName);
      }
    }

    if (filterTypes.Count > 1)
    {
      throw new InvalidOperationException(
        $"Behavior '{behaviorType.Name}' implements multiple INuruBehavior<T> interfaces ({string.Join(", ", filterTypes)}). " +
        $"A behavior may only implement one filtered interface. Location: {invocation.GetLocation().GetLineSpan()}");
    }

    return filterTypes.Count == 1 ? filterTypes[0] : null;
  }

  private static ImmutableArray<ParameterBinding> ExtractBehaviorConstructorDependencies(INamedTypeSymbol behaviorType)
  {
    IMethodSymbol? constructor = behaviorType.Constructors
      .FirstOrDefault(c => !c.IsImplicitlyDeclared && c.DeclaredAccessibility == Accessibility.Public);

    if (constructor is null || constructor.Parameters.Length == 0)
      return [];

    ImmutableArray<ParameterBinding>.Builder deps = ImmutableArray.CreateBuilder<ParameterBinding>();

    foreach (IParameterSymbol param in constructor.Parameters)
    {
      string paramTypeName = param.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      deps.Add(ParameterBinding.FromService(param.Name, paramTypeName));
    }

    return deps.ToImmutable();
  }

  private static string? FindNestedStateClass(INamedTypeSymbol behaviorType)
  {
    INamedTypeSymbol? stateType = behaviorType.GetTypeMembers("State").FirstOrDefault();

    if (stateType is null)
      return null;

    INamedTypeSymbol? baseType = stateType.BaseType;
    while (baseType is not null)
    {
      if (baseType.Name == "BehaviorContext" &&
          baseType.ContainingNamespace.ToDisplayString() == "TimeWarp.Nuru")
      {
        return stateType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      }

      baseType = baseType.BaseType;
    }

    return null;
  }

  private static object? DispatchUseTerminal(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("UseTerminal() must be called on an app builder.");
    }

    return appBuilder.UseTerminal();
  }

  private object? DispatchUseTelemetry(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("UseTelemetry() must be called on an app builder.");
    }

    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args?.Arguments.Count > 0)
    {
      TelemetryModel? customOptions = TelemetryOptionsExtractor.Extract(invocation, SemanticModel, CollectedDiagnostics, CancellationToken);
      if (customOptions is not null)
      {
        return appBuilder.UseTelemetry(customOptions);
      }
    }

    return appBuilder.UseTelemetry();
  }

  private static object? DispatchUseMicrosoftDependencyInjection(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("UseMicrosoftDependencyInjection() must be called on an app builder.");
    }

    return appBuilder.UseMicrosoftDependencyInjection();
  }

  private static object? DispatchUseDirectInvoke(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
      throw new InvalidOperationException("UseDirectInvoke() must be called on an app builder.");

    return appBuilder.UseDirectInvoke();
  }

  private static object? DispatchUseVerbatimRendererOutput(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
      throw new InvalidOperationException("UseVerbatimRendererOutput() must be called on an app builder.");

    return appBuilder.UseVerbatimRendererOutput();
  }

  private static object? DispatchUseProblemRendererForErrors(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
      throw new InvalidOperationException("UseProblemRendererForErrors() must be called on an app builder.");

    return appBuilder.UseProblemRendererForErrors();
  }

  private static object? DispatchEnableCompletion(object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("EnableCompletion() must be called on an app builder.");
    }

    return appBuilder.EnableCompletion();
  }

  private object? DispatchAddTypeConverter(InvocationExpressionSyntax invocation, object? receiver)
  {
    if (receiver is not IIrAppBuilder appBuilder)
    {
      throw new InvalidOperationException("AddTypeConverter() must be called on an app builder.");
    }

    ArgumentSyntax? arg = invocation.ArgumentList.Arguments.FirstOrDefault();
    if (arg?.Expression is ObjectCreationExpressionSyntax objectCreation)
    {
      string converterTypeName;
      string targetTypeName = "";
      string? constraintAlias;

      INamedTypeSymbol? resolvedType =
        TypeSyntaxResolver.ResolveType(SemanticModel, objectCreation.Type, CancellationToken) as INamedTypeSymbol;

      if (resolvedType is not null)
      {
        converterTypeName = resolvedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        if (resolvedType.IsGenericType && resolvedType.TypeArguments.Length > 0)
        {
          ITypeSymbol targetType = resolvedType.TypeArguments[0];
          targetTypeName = targetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }
        else
        {
          targetTypeName = ReadConverterTargetTypeName(resolvedType) ?? "";
        }

        constraintAlias = ReadConverterConstraintAlias(resolvedType);
      }
      else
      {
        CollectedDiagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.UnresolvedTypeConverterType,
          objectCreation.Type.GetLocation()));
        return appBuilder;
      }

      CustomConverterDefinition converter = new(
        ConverterTypeName: converterTypeName,
        TargetTypeName: targetTypeName,
        ConstraintAlias: constraintAlias);

      return appBuilder.AddTypeConverter(converter);
    }

    return appBuilder;
  }
}
