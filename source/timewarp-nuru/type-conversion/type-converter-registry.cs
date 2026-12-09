#region Purpose
// Default ITypeConverterRegistry that holds custom route type converters, indexed by constraint name and
// target type.
#endregion

#region Design
// Holds custom converters only: built-in types are handled by DefaultTypeConverters, which is
// consulted first and allocates nothing. The two dictionaries are created lazily on first
// registration, so an app without custom converters pays nothing. A converter registers under
// its target type name and its alias, case-insensitively, and later registrations replace
// earlier ones.
// TryConvert by constraint name strips a trailing '?' first. A nullable built-in converts to its underlying
// type (boxing supplies the nullable wrapper); a non-nullable default conversion that fails falls through to
// the custom converters. Lookups by type handle Nullable<T> the same way and try the default conversions
// (no allocations) before the custom ones.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): No source in the library or generators constructs or consumes
//     TypeConverterRegistry or ITypeConverterRegistry; only tests use them. Custom converters
//     reach routes through compile-time AddTypeConverter. Is this registry public API a
//     consumer is meant to call, or a runtime remnant that can be internalized or removed?
#endregion

namespace TimeWarp.Nuru;

public class TypeConverterRegistry : ITypeConverterRegistry
{
  private Dictionary<string, IRouteTypeConverter>? ConvertersByConstraint;
  private Dictionary<Type, IRouteTypeConverter>? ConvertersByType;

  public TypeConverterRegistry()
  {
  }

  public void RegisterConverter(IRouteTypeConverter routeTypeConverter)
  {
    ArgumentNullException.ThrowIfNull(routeTypeConverter);

    ConvertersByConstraint ??= [with(StringComparer.OrdinalIgnoreCase)];
    ConvertersByType ??= [];

    ConvertersByConstraint[routeTypeConverter.TargetType.Name] = routeTypeConverter;

    if (routeTypeConverter.ConstraintAlias is not null)
    {
      ConvertersByConstraint[routeTypeConverter.ConstraintAlias] = routeTypeConverter;
    }

    ConvertersByType[routeTypeConverter.TargetType] = routeTypeConverter;
  }

  public IRouteTypeConverter? GetConverterByConstraint(string constraintName)
  {
    ArgumentNullException.ThrowIfNull(constraintName);

    if (constraintName.Length == 0)
      return null;

    return ConvertersByConstraint?.TryGetValue(constraintName, out IRouteTypeConverter? routeTypeConverter) == true ? routeTypeConverter : null;
  }

  public IRouteTypeConverter? GetConverterByType(Type targetType)
  {
    if (targetType is null)
      return null;

    return ConvertersByType?.TryGetValue(targetType, out IRouteTypeConverter? routeTypeConverter) == true ? routeTypeConverter : null;
  }

  public bool TryConvert(string value, string constraintName, out object? result)
  {
    ArgumentNullException.ThrowIfNull(value);
    ArgumentNullException.ThrowIfNull(constraintName);

    string actualConstraint = constraintName;
    bool isNullable = false;
    if (constraintName.EndsWith('?', StringComparison.Ordinal))
    {
      actualConstraint = constraintName[..^1];
      isNullable = true;
    }

    Type? targetType = DefaultTypeConverters.GetTypeForConstraint(actualConstraint);
    if (targetType is not null)
    {
      if (isNullable)
      {
        return DefaultTypeConverters.TryConvert(value, targetType, out result);
      }
      else if (DefaultTypeConverters.TryConvert(value, targetType, out result))
      {
        return true;
      }
    }

    IRouteTypeConverter? routeTypeConverter = GetConverterByConstraint(actualConstraint);
    if (routeTypeConverter is null)
    {
      result = null;
      return false;
    }

    return routeTypeConverter.TryConvert(value, out result);
  }

  public bool TryConvert(string value, Type targetType, out object? result)
  {
    ArgumentNullException.ThrowIfNull(value);
    ArgumentNullException.ThrowIfNull(targetType);

    Type? underlyingType = Nullable.GetUnderlyingType(targetType);
    if (underlyingType is not null)
    {
      if (DefaultTypeConverters.TryConvert(value, underlyingType, out result))
      {
        return true;
      }

      IRouteTypeConverter? underlyingRouteTypeConverter = GetConverterByType(underlyingType);
      if (underlyingRouteTypeConverter is not null && underlyingRouteTypeConverter.TryConvert(value, out result))
      {
        return true;
      }

      result = null;
      return false;
    }

    if (DefaultTypeConverters.TryConvert(value, targetType, out result))
      return true;

    IRouteTypeConverter? routeTypeConverter = GetConverterByType(targetType);
    if (routeTypeConverter is null)
    {
      result = null;
      return false;
    }

    return routeTypeConverter.TryConvert(value, out result);
  }

}
