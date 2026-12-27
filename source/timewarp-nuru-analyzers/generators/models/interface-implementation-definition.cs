#region Purpose
// Generator model for an interface declared via .Implements<T>() on a delegate route.
#endregion

#region Design
// - `FullInterfaceTypeName` carries the `global::` prefix.
// - `PropertyAssignment.ValueExpression` is source text emitted directly into the generated property getter
//   (e.g. `"admin:execute"` or `42`).
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record InterfaceImplementationDefinition(
  string FullInterfaceTypeName,
  EquatableArray<PropertyAssignment> PropertiesEquatableArray);

public sealed record PropertyAssignment(
  string PropertyName,
  string PropertyType,
  string ValueExpression);
