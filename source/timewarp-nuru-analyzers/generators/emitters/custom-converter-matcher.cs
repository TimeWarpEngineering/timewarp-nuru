#region Purpose
// Finds the registered custom type converter for a route type constraint.
#endregion

#region Design
// One rule for every caller: the route matcher, the option conversions, the json-args binder, and the
// unknown-constraint validator (NURU_S010). A constraint matches a converter by, in order of the
// converter list: fully qualified target type, simple target type name, ConstraintAlias, or the
// converter name minus its "Converter" suffix. All comparisons ignore case.
// - A default (uninitialized) ImmutableArray throws on enumeration, so it is treated as no converters.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CustomConverterMatcher
{
  private const string GlobalPrefix = "global::";
  private const string ConverterSuffix = "Converter";

  public static CustomConverterDefinition? Find(string? constraint, IEnumerable<CustomConverterDefinition>? converters)
  {
    if (string.IsNullOrEmpty(constraint) || converters is null)
      return null;

    if (converters is ImmutableArray<CustomConverterDefinition> { IsDefault: true })
      return null;

    return converters.FirstOrDefault(customConverterDefinition => Matches(customConverterDefinition, constraint!));
  }

  private static bool Matches(CustomConverterDefinition customConverterDefinition, string constraint) =>
    string.Equals(customConverterDefinition.TargetTypeName, constraint, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(SimpleTypeName(customConverterDefinition.TargetTypeName), constraint, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(customConverterDefinition.ConstraintAlias, constraint, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(TargetTypeFromConverterName(customConverterDefinition.ConverterTypeName), constraint, StringComparison.OrdinalIgnoreCase);

  public static string SimpleTypeName(string fullyQualifiedName)
  {
    if (fullyQualifiedName.StartsWith(GlobalPrefix, StringComparison.Ordinal))
      fullyQualifiedName = fullyQualifiedName[GlobalPrefix.Length..];

    int lastDot = fullyQualifiedName.LastIndexOf('.', StringComparison.Ordinal);
    return lastDot >= 0 ? fullyQualifiedName[(lastDot + 1)..] : fullyQualifiedName;
  }

  public static string TargetTypeFromConverterName(string converterTypeName)
  {
    string simpleName = SimpleTypeName(converterTypeName);
    if (simpleName.EndsWith(ConverterSuffix, StringComparison.Ordinal) && simpleName.Length > ConverterSuffix.Length)
      return simpleName[..^ConverterSuffix.Length];

    return simpleName;
  }
}
