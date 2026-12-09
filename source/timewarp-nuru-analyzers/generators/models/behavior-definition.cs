#region Purpose
// IR record for a pipeline behavior (middleware) registration: type, order, scope, and constructor dependencies.
#endregion

#region Design
// - `Order` is the execution order; lower values run first.
// - `FilterTypeName` is the filter interface (TFilter of `INuruBehavior<TFilter>`); null means a global
//   behavior. A filtered behavior only applies to routes whose command implements that interface.
// - `StateTypeName` names a nested State class; when null the generator creates an empty `<Short>_GeneratedState`.
// - `SafeIdentifierName` replaces dots with underscores after dropping `global::`, for field names in generated code.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record BehaviorDefinition(
  string FullTypeName,
  int Order,
  BehaviorScope AppliesToBehaviorScope,
  EquatableArray<ParameterBinding> ConstructorDependenciesEquatableArray,
  string? StateTypeName,
  string? FilterTypeName = null)
{
  public static BehaviorDefinition ForAll(
    string fullTypeName,
    int order = 0,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray = default,
    string? stateTypeName = null) => new(
    FullTypeName: fullTypeName,
    Order: order,
    AppliesToBehaviorScope: BehaviorScope.All,
    ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray.IsDefault ? [] : constructorDependenciesEquatableArray,
    StateTypeName: stateTypeName,
    FilterTypeName: null);

  public static BehaviorDefinition ForFilter(
    string fullTypeName,
    string filterTypeName,
    int order = 0,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray = default,
    string? stateTypeName = null) => new(
    FullTypeName: fullTypeName,
    Order: order,
    AppliesToBehaviorScope: BehaviorScope.All,
    ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray.IsDefault ? [] : constructorDependenciesEquatableArray,
    StateTypeName: stateTypeName,
    FilterTypeName: filterTypeName);

  public static BehaviorDefinition ForCommands(
    string fullTypeName,
    int order = 0,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray = default,
    string? stateTypeName = null) => new(
    FullTypeName: fullTypeName,
    Order: order,
    AppliesToBehaviorScope: BehaviorScope.Commands,
    ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray.IsDefault ? [] : constructorDependenciesEquatableArray,
    StateTypeName: stateTypeName,
    FilterTypeName: null);

  public static BehaviorDefinition ForQueries(
    string fullTypeName,
    int order = 0,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray = default,
    string? stateTypeName = null) => new(
    FullTypeName: fullTypeName,
    Order: order,
    AppliesToBehaviorScope: BehaviorScope.Queries,
    ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray.IsDefault ? [] : constructorDependenciesEquatableArray,
    StateTypeName: stateTypeName,
    FilterTypeName: null);

  public bool HasCustomState => StateTypeName is not null;

  public bool IsFiltered => FilterTypeName is not null;

  public string EffectiveStateTypeName => StateTypeName ?? $"{ShortTypeName}_GeneratedState";

  public string ShortTypeName
  {
    get
    {
      string typeName = FullTypeName;
      if (typeName.StartsWith("global::", StringComparison.Ordinal))
        typeName = typeName[8..];

      int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
      return lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
    }
  }

  public string SafeIdentifierName
  {
    get
    {
      string typeName = FullTypeName;
      if (typeName.StartsWith("global::", StringComparison.Ordinal))
        typeName = typeName[8..];

      return typeName.Replace(".", "_", StringComparison.Ordinal);
    }
  }
}

public enum BehaviorScope
{
  All,

  Commands,

  Queries
}
