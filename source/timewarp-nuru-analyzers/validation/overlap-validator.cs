#region Purpose
// Detects overlapping, duplicate, and unreachable routes (NURU_R001-R003).
#endregion

#region Design
// - Structure signature is a normalized form that ignores parameter names and types, so `get {id:int}`, `get
//   {name:string}` and `get {x}` share one signature; `{id:int?}` keeps its optional marker and `{*args}` its
//   catch-all marker. Routes sharing a signature are checked for duplicates (R002) and type-constraint
//   conflicts (R001).
// - Required signature holds only literals, required parameters, required options with values,
//   effectively-required flags and the end-of-options separator. Routes sharing a required signature match
//   the same core inputs and are checked for unreachability (R003).
// - The required signature excludes optional options, bound boolean flags (optional at match time), optional
//   parameters and catch-all parameters.
// - An unbound boolean flag is a route discriminator: `list --all` with no bool parameter must be present to
//   match, so it is part of the required signature and differs from `list {filter?}`.
// - Both signatures include the group prefix, and the structure signature uses the option's long form with
//   its value normalized.
// - Exact duplicate patterns are reported (by EffectivePattern) before type-constraint conflicts, so
//   ConstraintsDiffer assumes the caller checked duplicates first.
// - A conflict exists when one parameter is typed and the other is not, or both are typed differently; option
//   value constraints are compared by option name when both options take a value.
// - Within a required-signature group routes are sorted by descending specificity; the earlier route shadows
//   the later ones, and with equal specificity the first wins and the second is unreachable. Identical
//   patterns are left to duplicate detection and each unreachable route is reported once.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class OverlapValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    ImmutableArray<RouteDefinition> routes,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    if (routes.Length < 2)
      return [];

    List<Diagnostic> diagnostics = [];

    Dictionary<string, List<RouteDefinition>> routesBySignature = [];

    foreach (RouteDefinition routeDefinition in routes)
    {
      string signature = ComputeStructureSignature(routeDefinition);

      if (!routesBySignature.TryGetValue(signature, out List<RouteDefinition>? group))
      {
        group = [];
        routesBySignature[signature] = group;
      }

      group.Add(routeDefinition);
    }

    foreach (KeyValuePair<string, List<RouteDefinition>> entryKeyValuePair in routesBySignature)
    {
      List<RouteDefinition> group = entryKeyValuePair.Value;
      if (group.Count < 2)
        continue;

      ImmutableArray<Diagnostic> groupDiagnostics = CheckGroupForTypeConflicts(group, routeLocations);
      diagnostics.AddRange(groupDiagnostics);
    }

    ImmutableArray<Diagnostic> unreachableDiagnostics = CheckForUnreachableRoutes(routes, routeLocations);
    diagnostics.AddRange(unreachableDiagnostics);

    return [.. diagnostics];
  }

  private static string ComputeStructureSignature(RouteDefinition routeDefinition)
  {
    StringBuilder signatureStringBuilder = new();

    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
    {
      signatureStringBuilder.Append(routeDefinition.GroupPrefix);
    }

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      if (signatureStringBuilder.Length > 0)
        signatureStringBuilder.Append(' ');

      switch (segmentDefinition)
      {
        case LiteralDefinition literalDefinition:
          signatureStringBuilder.Append(literalDefinition.Value);
          break;

        case ParameterDefinition parameterDefinition:
          if (parameterDefinition.IsCatchAll)
          {
            signatureStringBuilder.Append("{*}");
          }
          else if (parameterDefinition.IsOptional)
          {
            signatureStringBuilder.Append("{P?}");
          }
          else
          {
            signatureStringBuilder.Append("{P}");
          }

          break;

        case OptionDefinition optionDefinition:
          string optionName = optionDefinition.LongFormWithPrefix ?? optionDefinition.ShortFormWithPrefix ?? "--option";
          signatureStringBuilder.Append(optionName);

          if (optionDefinition.ExpectsValue)
          {
            if (optionDefinition.ParameterIsOptional)
            {
              signatureStringBuilder.Append(" {P?}");
            }
            else
            {
              signatureStringBuilder.Append(" {P}");
            }
          }

          break;

        case EndOfOptionsSeparatorDefinition:
          signatureStringBuilder.Append("--");
          break;
      }
    }

    return signatureStringBuilder.ToString();
  }

  private static ImmutableArray<Diagnostic> CheckGroupForTypeConflicts(
    List<RouteDefinition> group,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    List<Diagnostic> diagnostics = [];

    for (int i = 0; i < group.Count; i++)
    {
      for (int j = i + 1; j < group.Count; j++)
      {
        RouteDefinition firstRouteDefinition = group[i];
        RouteDefinition secondRouteDefinition = group[j];

        if (firstRouteDefinition.EffectivePattern == secondRouteDefinition.EffectivePattern)
        {
          Location location = RouteLocationLookup.FindOrNone(firstRouteDefinition, routeLocations);

          Diagnostic diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.DuplicateRoutePatternDiagnosticDescriptor,
            location,
            firstRouteDefinition.EffectivePattern);

          diagnostics.Add(diagnostic);
          continue;
        }

        if (HaveDifferentTypeConstraints(firstRouteDefinition, secondRouteDefinition))
        {
          Location location = RouteLocationLookup.FindOrNone(firstRouteDefinition, routeLocations);

          Diagnostic diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.OverlappingTypeConstraintsDiagnosticDescriptor,
            location,
            firstRouteDefinition.EffectivePattern,
            secondRouteDefinition.EffectivePattern);

          diagnostics.Add(diagnostic);
        }
      }
    }

    return [.. diagnostics];
  }

  private static bool HaveDifferentTypeConstraints(RouteDefinition firstRouteDefinition, RouteDefinition secondRouteDefinition)
  {
    List<ParameterDefinition> params1 = [.. firstRouteDefinition.Parameters];
    List<ParameterDefinition> params2 = [.. secondRouteDefinition.Parameters];

    if (params1.Count != params2.Count)
      return false;

    for (int i = 0; i < params1.Count; i++)
    {
      ParameterDefinition firstParameterDefinition = params1[i];
      ParameterDefinition secondParameterDefinition = params2[i];

      bool p1HasType = !string.IsNullOrEmpty(firstParameterDefinition.TypeConstraint);
      bool p2HasType = !string.IsNullOrEmpty(secondParameterDefinition.TypeConstraint);

      if (p1HasType != p2HasType)
      {
        return true;
      }

      if (p1HasType && p2HasType && firstParameterDefinition.TypeConstraint != secondParameterDefinition.TypeConstraint)
      {
        return true;
      }
    }

    List<OptionDefinition> opts1 = [.. firstRouteDefinition.Options];
    List<OptionDefinition> opts2 = [.. secondRouteDefinition.Options];

    foreach (OptionDefinition firstOptionDefinition in opts1)
    {
      OptionDefinition? secondOptionDefinition = opts2.FirstOrDefault(optionDefinition =>
        optionDefinition.LongForm == firstOptionDefinition.LongForm || optionDefinition.ShortForm == firstOptionDefinition.ShortForm);

      if (secondOptionDefinition is null)
        continue;

      if (firstOptionDefinition.ExpectsValue && secondOptionDefinition.ExpectsValue)
      {
        bool opt1HasType = !string.IsNullOrEmpty(firstOptionDefinition.TypeConstraint);
        bool opt2HasType = !string.IsNullOrEmpty(secondOptionDefinition.TypeConstraint);

        if (opt1HasType != opt2HasType)
          return true;

        if (opt1HasType && opt2HasType && firstOptionDefinition.TypeConstraint != secondOptionDefinition.TypeConstraint)
          return true;
      }
    }

    return false;
  }

  private static string ComputeRequiredSignature(RouteDefinition routeDefinition)
  {
    StringBuilder signatureStringBuilder = new();

    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
    {
      signatureStringBuilder.Append(routeDefinition.GroupPrefix);
    }

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      switch (segmentDefinition)
      {
        case LiteralDefinition literalDefinition:
          if (signatureStringBuilder.Length > 0)
            signatureStringBuilder.Append(' ');
          signatureStringBuilder.Append(literalDefinition.Value);
          break;

        case ParameterDefinition parameterDefinition when !parameterDefinition.IsOptional && !parameterDefinition.IsCatchAll:
          if (signatureStringBuilder.Length > 0)
            signatureStringBuilder.Append(' ');
          signatureStringBuilder.Append("{P}");
          break;

        case OptionDefinition optionDefinition when optionDefinition.IsFlag && !optionDefinition.IsOptional && !optionDefinition.IsFlagBound(routeDefinition):
          if (signatureStringBuilder.Length > 0)
            signatureStringBuilder.Append(' ');
          signatureStringBuilder.Append(optionDefinition.LongFormWithPrefix ?? optionDefinition.ShortFormWithPrefix ?? "--opt");
          break;

        case OptionDefinition optionDefinition when !optionDefinition.IsOptional && optionDefinition.ExpectsValue:
          if (signatureStringBuilder.Length > 0)
            signatureStringBuilder.Append(' ');
          signatureStringBuilder.Append(optionDefinition.LongFormWithPrefix ?? optionDefinition.ShortFormWithPrefix ?? "--opt");
          signatureStringBuilder.Append(optionDefinition.ParameterIsOptional ? " {P?}" : " {P}");
          break;

        case EndOfOptionsSeparatorDefinition:
          if (signatureStringBuilder.Length > 0)
            signatureStringBuilder.Append(' ');
          signatureStringBuilder.Append("--");
          break;
      }
    }

    return signatureStringBuilder.ToString();
  }

  private static ImmutableArray<Diagnostic> CheckForUnreachableRoutes(
    ImmutableArray<RouteDefinition> routes,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    List<Diagnostic> diagnostics = [];

    Dictionary<string, List<RouteDefinition>> routesByRequiredSignature = [];

    foreach (RouteDefinition routeDefinition in routes)
    {
      string requiredSig = ComputeRequiredSignature(routeDefinition);

      if (!routesByRequiredSignature.TryGetValue(requiredSig, out List<RouteDefinition>? group))
      {
        group = [];
        routesByRequiredSignature[requiredSig] = group;
      }

      group.Add(routeDefinition);
    }

    foreach (KeyValuePair<string, List<RouteDefinition>> entryKeyValuePair in routesByRequiredSignature)
    {
      List<RouteDefinition> group = entryKeyValuePair.Value;
      if (group.Count < 2)
        continue;

      List<RouteDefinition> sortedGroup = [.. group.OrderByDescending(eachRouteDefinition => eachRouteDefinition.ComputedSpecificity)];

      HashSet<string> reportedUnreachable = [];

      for (int i = 0; i < sortedGroup.Count; i++)
      {
        RouteDefinition higherRouteDefinition = sortedGroup[i];

        for (int j = i + 1; j < sortedGroup.Count; j++)
        {
          RouteDefinition lowerRouteDefinition = sortedGroup[j];

          if (higherRouteDefinition.EffectivePattern == lowerRouteDefinition.EffectivePattern)
            continue;

          if (reportedUnreachable.Contains(lowerRouteDefinition.EffectivePattern))
            continue;

          {
            Location location = RouteLocationLookup.FindOrNone(lowerRouteDefinition, routeLocations);

            Location? higherLocation = RouteLocationLookup.Find(higherRouteDefinition, routeLocations);

            IEnumerable<Location> additionalLocations = higherLocation is not null
              ? [higherLocation]
              : [];

            string higherLocationString = FormatLocation(higherLocation);

            Diagnostic diagnostic = Diagnostic.Create(
              DiagnosticDescriptors.UnreachableRouteDiagnosticDescriptor,
              location,
              additionalLocations,
              lowerRouteDefinition.EffectivePattern,
              higherRouteDefinition.EffectivePattern,
              higherRouteDefinition.ComputedSpecificity,
              lowerRouteDefinition.ComputedSpecificity,
              higherLocationString);

            diagnostics.Add(diagnostic);
            reportedUnreachable.Add(lowerRouteDefinition.EffectivePattern);
          }
        }
      }
    }

    return [.. diagnostics];
  }

  private static string FormatLocation(Location? location)
  {
    if (location is null || location == Location.None)
      return "unknown location";

    FileLinePositionSpan fileLinePositionSpan = location.GetLineSpan();
    if (!fileLinePositionSpan.IsValid)
      return "unknown location";

    string filePath = fileLinePositionSpan.Path;
    int line = fileLinePositionSpan.StartLinePosition.Line + 1;

    string fileName = Path.GetFileName(filePath);

    return $"{fileName}:{line}";
  }
}
