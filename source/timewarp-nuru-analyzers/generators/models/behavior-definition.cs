#region Purpose
// IR record for a pipeline behavior (middleware) registration: type, order, filter, and constructor dependencies.
#endregion

#region Design
// - `Order` is the execution order; lower values run first.
// - `FilterTypeName` is the filter interface (TFilter of `INuruBehavior<TFilter>`); null means a global
//   behavior. A filtered behavior only applies to routes whose command implements that interface.
// - Behavior field names use
//   CSharpIdentifierUtils.TypeNameSuffix to encode the full type, including generic arguments.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record BehaviorDefinition(
  string FullTypeName,
  int Order,
  EquatableArray<ParameterBinding> ConstructorDependenciesEquatableArray,
  string? FilterTypeName = null)
{
  public static BehaviorDefinition ForAll(
    string fullTypeName,
    int order = 0,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray = default) => new(
    FullTypeName: fullTypeName,
    Order: order,
    ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray.IsDefault ? [] : constructorDependenciesEquatableArray,
    FilterTypeName: null);

  public static BehaviorDefinition ForFilter(
    string fullTypeName,
    string filterTypeName,
    int order = 0,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray = default) => new(
    FullTypeName: fullTypeName,
    Order: order,
    ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray.IsDefault ? [] : constructorDependenciesEquatableArray,
    FilterTypeName: filterTypeName);

  public bool IsFiltered => FilterTypeName is not null;
}
