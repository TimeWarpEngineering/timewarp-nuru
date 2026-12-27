#region Purpose
// Abstract base and concrete types for the parsed segments of a route pattern in the generator model.
#endregion

#region Design
// - `Position` is the zero-based index of the segment in the route.
// - Specificity contributions: literal 1000; required parameter 100; optional parameter 50; catch-all 10;
//   required option 75; optional option 25; end-of-options separator 0 (a structural marker, not a
//   discriminator).
// - `LiteralDefinition.NormalizedValue` is lowercased for matching.
// - `ParameterDefinition.PatternSyntax` renders PatternParser syntax: `{name}`, `{name:type}`, `{name?}`,
//   `{name:type?}`, `{*name:type}` for catch-all and `{**name}` for raw; optional is never `[name]`.
//   `TypeConstraint` keeps a trailing `?` when the source wrote `{name:type?}`.
// - `IsRaw` is a catch-all that takes every remaining token unchanged.
// - `OptionDefinition.LongForm` is null for short-only options; an option must have at least one form or
//   `PatternSyntax` throws.
// - `IsFlagBound` compares the handler's Flag bindings by `LongForm ?? ShortForm` (mirroring
//   `ParameterBinding` creation). Bound flags stay optional at match time (present is true, absent is false);
//   unbound flags act as route discriminators and are required to match.
// - `IsJsonValue` means the member binds as one JSON value through `--json-args`; `IsJsonStringValue` means
//   its own type is written as a JSON string by its converter (a typed ID), so the binder takes a JSON
//   string.
// - `CapabilityRequired`, `CapabilityType` and `CapabilityDefaultValue` override what `--capabilities`
//   reports when it differs from the pattern; a null `CapabilityDefaultValue` omits the default.
// - `DefaultValueLiteral` is the literal source of the property or handler parameter default (e.g. `1`, `"default"`).
// - `IsInitOnly` and `IsRequiredMember` record the `init` accessor and the C# `required` modifier.
#endregion

namespace TimeWarp.Nuru.Generators;

public abstract record SegmentDefinition(int Position)
{
  public abstract int SpecificityContribution { get; }
}

public sealed record LiteralDefinition(int Position, string Value)
  : SegmentDefinition(Position)
{
  public override int SpecificityContribution => 1000;

  public string NormalizedValue => Value.ToLowerInvariant();
}

public sealed record ParameterDefinition(
  int Position,
  string Name,
  string? TypeConstraint,
  string? Description,
  bool IsOptional,
  bool IsCatchAll,
  string? ResolvedClrTypeName,
  string? DefaultValue = null,
  bool IsRaw = false)
  : SegmentDefinition(Position)
{
  public override int SpecificityContribution
  {
    get
    {
      if (IsCatchAll)
        return 10;

      return IsOptional ? 50 : 100;
    }
  }

  public string CamelCaseName =>
    string.IsNullOrEmpty(Name) ? Name : char.ToLowerInvariant(Name[0]) + Name[1..];

  public bool HasTypeConstraint => !string.IsNullOrEmpty(TypeConstraint);

  public string PatternSyntax
  {
    get
    {
      string baseType = HasTypeConstraint ? TypeConstraint!.TrimEnd('?') : "";
      string typeSpec = HasTypeConstraint ? $":{baseType}" : "";
      if (IsRaw)
        return $"{{**{Name}}}";
      if (IsCatchAll)
        return $"{{*{Name}{typeSpec}}}";
      if (IsOptional)
        return HasTypeConstraint ? $"{{{Name}{typeSpec}?}}" : $"{{{Name}?}}";
      return $"{{{Name}{typeSpec}}}";
    }
  }
}

public sealed record OptionDefinition(
  int Position,
  string? LongForm,
  string? ShortForm,
  string? ParameterName,
  string? TypeConstraint,
  string? Description,
  bool ExpectsValue,
  bool IsOptional,
  bool IsRepeated,
  bool ParameterIsOptional,
  string? ResolvedClrTypeName,
  string? DefaultValueLiteral = null,
  bool IsJsonValue = false,
  bool? CapabilityRequired = null,
  string? CapabilityType = null,
  bool IsInitOnly = false,
  string? CapabilityDefaultValue = null,
  bool IsRequiredMember = false,
  EquatableArray<JsonStringType> JsonStringTypesEquatableArray = default)
  : SegmentDefinition(Position)
{
  public override int SpecificityContribution =>
    IsOptional ? 25 : 75;

  public bool IsFlag => !ExpectsValue;

  public bool IsJsonStringValue =>
    IsJsonValue
    && ResolvedClrTypeName is string typeName
    && JsonStringTypesEquatableArray.Any(jsonStringType => jsonStringType.TypeName == typeName.TrimEnd('?'));

  public bool IsFlagBound(RouteDefinition routeDefinition)
  {
    ArgumentNullException.ThrowIfNull(routeDefinition);
    string optionName = LongForm ?? ShortForm!;
    return routeDefinition.HandlerDefinition.ParametersEquatableArray.Any(parameterBinding =>
      parameterBinding.BindingSource == BindingSource.Flag &&
      string.Equals(parameterBinding.SourceName, optionName, StringComparison.OrdinalIgnoreCase));
  }

  public string? LongFormWithPrefix => LongForm is not null ? $"--{LongForm}" : null;

  public string? ShortFormWithPrefix => ShortForm is not null ? $"-{ShortForm}" : null;

  public IEnumerable<string> AllForms
  {
    get
    {
      if (LongFormWithPrefix is not null)
        yield return LongFormWithPrefix;
      if (ShortFormWithPrefix is not null)
        yield return ShortFormWithPrefix;
    }
  }

  public string PatternSyntax
  {
    get
    {
      string forms = (LongForm, ShortForm) switch
      {
        (not null, not null) => $"--{LongForm},-{ShortForm}",
        (not null, null) => $"--{LongForm}",
        (null, not null) => $"-{ShortForm}",
        _ => throw new InvalidOperationException("Option must have at least one form")
      };

      if (!ExpectsValue)
        return IsOptional ? $"{forms}?" : forms;

      string paramPart = ParameterIsOptional
        ? $"{{{ParameterName}?}}"
        : $"{{{ParameterName}}}";

      return $"{forms} {paramPart}";
    }
  }
}

public sealed record EndOfOptionsSeparatorDefinition(int Position)
  : SegmentDefinition(Position)
{
  public override int SpecificityContribution => 0;
}
