#region Purpose
// Contract for a registry that stores route type converters and looks them up by constraint name or target
// type.
#endregion

namespace TimeWarp.Nuru;

public interface ITypeConverterRegistry
{
  void RegisterConverter(IRouteTypeConverter routeTypeConverter);
  IRouteTypeConverter? GetConverterByConstraint(string constraintName);
  IRouteTypeConverter? GetConverterByType(Type targetType);
  bool TryConvert(string value, string constraintName, out object? result);
  bool TryConvert(string value, Type targetType, out object? result);
}
