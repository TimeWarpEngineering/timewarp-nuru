#region Purpose
// Reports NURU_S010 when a fluent route's type constraint names no conversion the generator knows,
// and tells the emitters which values to declare without a conversion.
#endregion

#region Design
// A typed {name:T} or --opt {name:T} converts through one of: a built-in parser (TypeConversionMap),
// EnumTypeConverter<T> for an enum handler parameter bound to that segment, or a custom converter
// registered on the app (CustomConverterMatcher: target type, simple name, ConstraintAlias, or the
// "XConverter" convention). A constraint that names none of them would fall through the emitters
// and produce CS0103 / CS0029 in generated code, so this check reports the route instead.
// List values convert less: a typed catch-all {*name:T} converts built-in element types only (the
// TypeConversionMap set, Uri, FileInfo, and DirectoryInfo included, through BuiltInElementParse), and a
// repeated option adds EnumTypeConverter<T> but has no custom converter path.
// Only Delegate and Method routes are checked: the user writes their constraint strings. [NuruRoute]
// and Map<T> endpoints (HandlerKind.Command) derive constraints from property CLR types and bind
// through their own path.
// IsUnresolved is the same rule for one value. The route matcher and the --json-args binder call it
// and declare the value as default (the handler's type) instead of a string, so the generated code
// still compiles and the only error the build reports is NURU_S010.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class UnknownTypeConstraintValidator
{
  private const string ScalarReason =
    "is not a built-in type, an enum handler parameter, or a converter registered with AddTypeConverter() (by target type name or ConstraintAlias)";

  private const string CatchAllReason =
    "is not a built-in type; a typed catch-all does not convert through an enum or a custom converter";

  private const string RepeatedOptionReason =
    "is not a built-in type or an enum handler parameter; a repeated option does not convert through a custom converter";

  public static ImmutableArray<Diagnostic> Validate(
    AppModel appModel,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    List<Diagnostic> diagnostics = [];
    EquatableArray<CustomConverterDefinition> convertersEquatableArray = appModel.CustomConvertersEquatableArray;

    foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
    {
      foreach (ParameterDefinition parameterDefinition in routeDefinition.Parameters)
      {
        if (!IsUnresolved(routeDefinition, parameterDefinition, convertersEquatableArray))
          continue;

        (string subject, string reason) = parameterDefinition.IsCatchAll
          ? ($"Catch-all parameter '{parameterDefinition.Name}'", CatchAllReason)
          : ($"Parameter '{parameterDefinition.Name}'", ScalarReason);
        diagnostics.Add(Create(routeDefinition, routeLocations, subject, parameterDefinition.TypeConstraint!, reason));
      }

      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        if (!IsUnresolved(routeDefinition, optionDefinition, convertersEquatableArray))
          continue;

        string display = optionDefinition.LongFormWithPrefix ?? optionDefinition.ShortFormWithPrefix!;
        string reason = optionDefinition.IsRepeated ? RepeatedOptionReason : ScalarReason;
        diagnostics.Add(Create(routeDefinition, routeLocations, $"Option '{display}'", optionDefinition.TypeConstraint!, reason));
      }
    }

    return [.. diagnostics];
  }

  internal static bool IsUnresolved(
    RouteDefinition routeDefinition,
    ParameterDefinition parameterDefinition,
    IEnumerable<CustomConverterDefinition>? converters)
  {
    if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command)
      return false;

    if (parameterDefinition.IsCatchAll)
      return !IsKnownListElement(parameterDefinition.TypeConstraint, allowEnum: false, [], routeDefinition);

    return !IsKnown(parameterDefinition.TypeConstraint, [parameterDefinition.Name], routeDefinition, converters);
  }

  internal static bool IsUnresolved(
    RouteDefinition routeDefinition,
    OptionDefinition optionDefinition,
    IEnumerable<CustomConverterDefinition>? converters)
  {
    if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command || optionDefinition.IsFlag || optionDefinition.IsJsonValue)
      return false;

    string?[] names = [optionDefinition.LongForm, optionDefinition.ShortForm, optionDefinition.ParameterName];
    return optionDefinition.IsRepeated
      ? !IsKnownListElement(optionDefinition.TypeConstraint, allowEnum: true, names, routeDefinition)
      : !IsKnown(optionDefinition.TypeConstraint, names, routeDefinition, converters);
  }

  private static bool IsKnown(
    string? typeConstraint,
    string?[] boundNames,
    RouteDefinition routeDefinition,
    IEnumerable<CustomConverterDefinition>? converters)
  {
    if (string.IsNullOrEmpty(typeConstraint))
      return true;

    string baseType = typeConstraint!.TrimEnd('?');
    if (TypeConversionMap.IsBuiltInType(baseType))
      return true;

    if (CustomConverterMatcher.Find(baseType, converters) is not null)
      return true;

    return IsEnumBound(boundNames, routeDefinition);
  }

  private static bool IsKnownListElement(string? typeConstraint, bool allowEnum, string?[] boundNames, RouteDefinition routeDefinition)
  {
    if (string.IsNullOrEmpty(typeConstraint))
      return true;

    string baseType = typeConstraint!.TrimEnd('?');
    if (TypeConversionMap.IsBuiltInType(baseType))
      return true;

    return allowEnum && IsEnumBound(boundNames, routeDefinition);
  }

  private static bool IsEnumBound(string?[] boundNames, RouteDefinition routeDefinition) =>
    routeDefinition.HandlerDefinition.ParametersEquatableArray.Any(parameterBinding =>
      parameterBinding.IsEnumType &&
      boundNames.Any(name => string.Equals(parameterBinding.SourceName, name, StringComparison.OrdinalIgnoreCase)));

  private static Diagnostic Create(
    RouteDefinition routeDefinition,
    IReadOnlyDictionary<string, Location> routeLocations,
    string subject,
    string typeConstraint,
    string reason) =>
    Diagnostic.Create(
      DiagnosticDescriptors.UnknownTypeConstraintDiagnosticDescriptor,
      RouteLocationLookup.FindOrNone(routeDefinition, routeLocations),
      subject,
      typeConstraint.TrimEnd('?'),
      routeDefinition.FullPattern,
      reason);
}
