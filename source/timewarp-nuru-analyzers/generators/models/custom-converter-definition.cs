#region Purpose
// Generator model for a custom type converter captured from an AddTypeConverter() call.
#endregion

#region Design
// - `ConstraintAlias` is the optional route-constraint alias (e.g. `email`); null means only the type name works.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record CustomConverterDefinition(
  string ConverterTypeName,
  string TargetTypeName,
  string? ConstraintAlias);
