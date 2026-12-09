#region Purpose
// Finds the route option that a command property binding reads, exact name first.
#endregion

#region Design
// --Quiet and --quiet are different options. An ignore-case match only applies to an
// option that no other binding claims by exact name. Command construction, the
// --json-args supplied flag, and the JSON slot assignment all use this one matcher,
// so they agree about which option (and which __supplied_ local) a property reads.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class OptionBindingMatcher
{
  internal static OptionDefinition? Match(RouteDefinition routeDefinition, ParameterBinding parameterBinding)
  {
    if (!IsOptionBinding(parameterBinding))
      return null;

    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      if (Matches(optionDefinition, parameterBinding, StringComparison.Ordinal))
        return optionDefinition;
    }

    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      if (Matches(optionDefinition, parameterBinding, StringComparison.OrdinalIgnoreCase) && !ClaimedByOther(routeDefinition, optionDefinition, parameterBinding))
        return optionDefinition;
    }

    return null;
  }

  private static bool ClaimedByOther(RouteDefinition routeDefinition, OptionDefinition optionDefinition, ParameterBinding parameterBinding)
  {
    foreach (ParameterBinding otherParameterBinding in routeDefinition.HandlerDefinition.ParametersEquatableArray)
    {
      if (!ReferenceEquals(otherParameterBinding, parameterBinding) && IsOptionBinding(otherParameterBinding) && Matches(optionDefinition, otherParameterBinding, StringComparison.Ordinal))
        return true;
    }

    return false;
  }

  private static bool IsOptionBinding(ParameterBinding parameterBinding) =>
    parameterBinding.BindingSource is BindingSource.Option or BindingSource.Flag;

  private static bool Matches(OptionDefinition optionDefinition, ParameterBinding parameterBinding, StringComparison stringComparison) =>
    string.Equals(optionDefinition.LongForm, parameterBinding.SourceName, stringComparison)
    || string.Equals(optionDefinition.ShortForm, parameterBinding.SourceName, stringComparison)
    || string.Equals(optionDefinition.ParameterName, parameterBinding.ParameterName, stringComparison);
}
