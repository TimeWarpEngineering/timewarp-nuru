#region Purpose
// Contract for a converter that turns a route parameter string into a strongly typed value.
#endregion

#region Design
// The extension point for custom route constraint types. Constraint names resolve by the target
// type's name first, with the alias as an optional shorter spelling. The generator recognizes
// AddTypeConverter(new X()) registrations at compile time, so converters stay discoverable
// without runtime scanning. TryConvert is non-throwing so a bad value becomes a routing error,
// not an exception.
// Alias null means only the type name works as the constraint ({param:EmailAddress}); when set, both
// {param:email} and {param:EmailAddress} work. TryConvert yields null in result on failure.
#endregion

namespace TimeWarp.Nuru;

public interface IRouteTypeConverter
{
  Type TargetType { get; }

  string? ConstraintAlias { get; }

  bool TryConvert(string value, out object? result);
}
