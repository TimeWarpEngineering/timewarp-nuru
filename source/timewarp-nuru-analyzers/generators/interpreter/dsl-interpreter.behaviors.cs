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
  private object? DispatchAddBehavior(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException(
        $"AddBehavior() must be called on an app builder. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
    {
      throw new InvalidOperationException(
        $"AddBehavior() requires a type argument. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    ExpressionSyntax argumentExpressionSyntax = argumentListSyntax.Arguments[0].Expression;
    if (argumentExpressionSyntax is TypeOfExpressionSyntax typeOfExpressionSyntax)
    {
      ITypeSymbol? behaviorTypeSymbol = TypeSyntaxResolver.ResolveType(SemanticModel, typeOfExpressionSyntax.Type, CancellationToken);
      if (behaviorTypeSymbol is INamedTypeSymbol namedTypeSymbol)
      {
        string typeName = namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        ImmutableArray<ParameterBinding> constructorDeps = ExtractBehaviorConstructorDependencies(namedTypeSymbol);

        string? stateTypeName = FindNestedStateClass(namedTypeSymbol);

        string? filterTypeName = ExtractBehaviorFilterType(namedTypeSymbol, invocationExpressionSyntax);

        BehaviorDefinition behaviorDefinition = filterTypeName is not null
          ? BehaviorDefinition.ForFilter(
              typeName,
              filterTypeName,
              order: 0,
              constructorDependenciesEquatableArray: constructorDeps,
              stateTypeName: stateTypeName)
          : BehaviorDefinition.ForAll(
              typeName,
              order: 0,
              constructorDependenciesEquatableArray: constructorDeps,
              stateTypeName: stateTypeName);

        return irAppBuilder.AddBehavior(behaviorDefinition);
      }
    }

    ReportUnreadable(argumentExpressionSyntax, "AddBehavior requires a typeof expression");
    return irAppBuilder;
  }

  private static string? ExtractBehaviorFilterType(INamedTypeSymbol behaviorNamedTypeSymbol, InvocationExpressionSyntax invocationExpressionSyntax)
  {
    List<string> filterTypes = [];

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in behaviorNamedTypeSymbol.AllInterfaces)
    {
      if (interfaceNamedTypeSymbol.IsGenericType &&
          interfaceNamedTypeSymbol.Name == "INuruBehavior" &&
          interfaceNamedTypeSymbol.ContainingNamespace.ToDisplayString() == "TimeWarp.Nuru" &&
          interfaceNamedTypeSymbol.TypeArguments.Length == 1)
      {
        string filterTypeName = interfaceNamedTypeSymbol.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        filterTypes.Add(filterTypeName);
      }
    }

    if (filterTypes.Count > 1)
    {
      throw new InvalidOperationException(
        $"Behavior '{behaviorNamedTypeSymbol.Name}' implements multiple INuruBehavior<T> interfaces ({string.Join(", ", filterTypes)}). " +
        $"A behavior may only implement one filtered interface. Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    return filterTypes.Count == 1 ? filterTypes[0] : null;
  }

  private static ImmutableArray<ParameterBinding> ExtractBehaviorConstructorDependencies(INamedTypeSymbol behaviorNamedTypeSymbol)
  {
    IMethodSymbol? constructorMethodSymbol = behaviorNamedTypeSymbol.Constructors
      .FirstOrDefault(methodSymbol => !methodSymbol.IsImplicitlyDeclared && methodSymbol.DeclaredAccessibility == Accessibility.Public);

    if (constructorMethodSymbol is null || constructorMethodSymbol.Parameters.Length == 0)
      return [];

    ImmutableArray<ParameterBinding>.Builder dependenciesBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();

    foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
    {
      string paramTypeName = parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      dependenciesBuilder.Add(ParameterBinding.FromService(parameterSymbol.Name, paramTypeName));
    }

    return dependenciesBuilder.ToImmutable();
  }

  private static string? FindNestedStateClass(INamedTypeSymbol behaviorNamedTypeSymbol)
  {
    INamedTypeSymbol? stateNamedTypeSymbol = behaviorNamedTypeSymbol.GetTypeMembers("State").FirstOrDefault();

    if (stateNamedTypeSymbol is null)
      return null;

    INamedTypeSymbol? baseNamedTypeSymbol = stateNamedTypeSymbol.BaseType;
    while (baseNamedTypeSymbol is not null)
    {
      if (baseNamedTypeSymbol.Name == "BehaviorContext" &&
          baseNamedTypeSymbol.ContainingNamespace.ToDisplayString() == "TimeWarp.Nuru")
      {
        return stateNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      }

      baseNamedTypeSymbol = baseNamedTypeSymbol.BaseType;
    }

    return null;
  }

  private static object? DispatchUseTerminal(object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("UseTerminal() must be called on an app builder.");
    }

    return irAppBuilder.UseTerminal();
  }

  private object? DispatchUseTelemetry(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("UseTelemetry() must be called on an app builder.");
    }

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax?.Arguments.Count > 0)
    {
      TelemetryModel? customOptionsTelemetryModel = TelemetryOptionsExtractor.Extract(invocationExpressionSyntax, SemanticModel, CollectedDiagnostics, CancellationToken);
      if (customOptionsTelemetryModel is not null)
      {
        return irAppBuilder.UseTelemetry(customOptionsTelemetryModel);
      }
    }

    return irAppBuilder.UseTelemetry();
  }

  private static object? DispatchUseMicrosoftDependencyInjection(object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("UseMicrosoftDependencyInjection() must be called on an app builder.");
    }

    return irAppBuilder.UseMicrosoftDependencyInjection();
  }

  private static object? DispatchUseDirectInvoke(object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
      throw new InvalidOperationException("UseDirectInvoke() must be called on an app builder.");

    return irAppBuilder.UseDirectInvoke();
  }

  private static object? DispatchUseVerbatimRendererOutput(object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
      throw new InvalidOperationException("UseVerbatimRendererOutput() must be called on an app builder.");

    return irAppBuilder.UseVerbatimRendererOutput();
  }

  private static object? DispatchUseProblemRendererForErrors(object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
      throw new InvalidOperationException("UseProblemRendererForErrors() must be called on an app builder.");

    return irAppBuilder.UseProblemRendererForErrors();
  }

  private static object? DispatchEnableCompletion(object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("EnableCompletion() must be called on an app builder.");
    }

    return irAppBuilder.EnableCompletion();
  }

  private object? DispatchAddTypeConverter(InvocationExpressionSyntax invocationExpressionSyntax, object? receiver)
  {
    if (receiver is not IIrAppBuilder irAppBuilder)
    {
      throw new InvalidOperationException("AddTypeConverter() must be called on an app builder.");
    }

    ArgumentSyntax? argumentSyntax = invocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault();
    if (argumentSyntax?.Expression is ObjectCreationExpressionSyntax objectCreationExpressionSyntax)
    {
      string converterTypeName;
      string targetTypeName = "";
      string? constraintAlias;

      INamedTypeSymbol? resolvedNamedTypeSymbol =
        TypeSyntaxResolver.ResolveType(SemanticModel, objectCreationExpressionSyntax.Type, CancellationToken) as INamedTypeSymbol;

      if (resolvedNamedTypeSymbol is not null)
      {
        converterTypeName = resolvedNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        if (resolvedNamedTypeSymbol.IsGenericType && resolvedNamedTypeSymbol.TypeArguments.Length > 0)
        {
          ITypeSymbol targetTypeSymbol = resolvedNamedTypeSymbol.TypeArguments[0];
          targetTypeName = targetTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }
        else
        {
          targetTypeName = ReadConverterTargetTypeName(resolvedNamedTypeSymbol) ?? "";
        }

        constraintAlias = ReadConverterConstraintAlias(resolvedNamedTypeSymbol);
      }
      else
      {
        CollectedDiagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.UnresolvedTypeConverterTypeDiagnosticDescriptor,
          objectCreationExpressionSyntax.Type.GetLocation()));
        return irAppBuilder;
      }

      CustomConverterDefinition customConverterDefinition = new(
        ConverterTypeName: converterTypeName,
        TargetTypeName: targetTypeName,
        ConstraintAlias: constraintAlias);

      return irAppBuilder.AddTypeConverter(customConverterDefinition);
    }

    ReportUnreadable(invocationExpressionSyntax.ArgumentList, "AddTypeConverter requires a converter construction");
    return irAppBuilder;
  }
}
