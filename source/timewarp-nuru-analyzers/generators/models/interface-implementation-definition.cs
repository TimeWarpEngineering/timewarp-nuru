#region Purpose
// Generator model for an interface declared via .Implements<T>() on a delegate route.
#endregion

#region Design
// - `FullInterfaceTypeName` carries the `global::` prefix; `ShortInterfaceName` strips it and the namespace.
// - `PropertyAssignment.ValueExpression` is source text emitted directly into the generated property getter
//   (e.g. `"admin:execute"` or `42`).
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record InterfaceImplementationDefinition(
  string FullInterfaceTypeName,
  EquatableArray<PropertyAssignment> PropertiesEquatableArray)
{
  public string ShortInterfaceName
  {
    get
    {
      string typeName = FullInterfaceTypeName;
      if (typeName.StartsWith("global::", StringComparison.Ordinal))
        typeName = typeName[8..];

      int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
      return lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
    }
  }
}

public sealed record PropertyAssignment(
  string PropertyName,
  string PropertyType,
  string ValueExpression);
