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

    foreach (RouteDefinition route in routes)
    {
      string signature = ComputeStructureSignature(route);

      if (!routesBySignature.TryGetValue(signature, out List<RouteDefinition>? group))
      {
        group = [];
        routesBySignature[signature] = group;
      }

      group.Add(route);
    }

    foreach (KeyValuePair<string, List<RouteDefinition>> entry in routesBySignature)
    {
      List<RouteDefinition> group = entry.Value;
      if (group.Count < 2)
        continue;

      ImmutableArray<Diagnostic> groupDiagnostics = CheckGroupForTypeConflicts(group, routeLocations);
      diagnostics.AddRange(groupDiagnostics);
    }

    ImmutableArray<Diagnostic> unreachableDiagnostics = CheckForUnreachableRoutes(routes, routeLocations);
    diagnostics.AddRange(unreachableDiagnostics);

    return [.. diagnostics];
  }

  private static string ComputeStructureSignature(RouteDefinition route)
  {
    StringBuilder signature = new();

    if (!string.IsNullOrEmpty(route.GroupPrefix))
    {
      signature.Append(route.GroupPrefix);
    }

    foreach (SegmentDefinition segment in route.Segments)
    {
      if (signature.Length > 0)
        signature.Append(' ');

      switch (segment)
      {
        case LiteralDefinition literal:
          signature.Append(literal.Value);
          break;

        case ParameterDefinition param:
          if (param.IsCatchAll)
          {
            signature.Append("{*}");
          }
          else if (param.IsOptional)
          {
            signature.Append("{P?}");
          }
          else
          {
            signature.Append("{P}");
          }

          break;

        case OptionDefinition option:
          string optionName = option.LongFormWithPrefix ?? option.ShortFormWithPrefix ?? "--option";
          signature.Append(optionName);

          if (option.ExpectsValue)
          {
            if (option.ParameterIsOptional)
            {
              signature.Append(" {P?}");
            }
            else
            {
              signature.Append(" {P}");
            }
          }

          break;

        case EndOfOptionsSeparatorDefinition:
          signature.Append("--");
          break;
      }
    }

    return signature.ToString();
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
        RouteDefinition route1 = group[i];
        RouteDefinition route2 = group[j];

        if (route1.EffectivePattern == route2.EffectivePattern)
        {
          Location location = RouteLocationLookup.FindOrNone(route1, routeLocations);

          Diagnostic diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.DuplicateRoutePattern,
            location,
            route1.EffectivePattern);

          diagnostics.Add(diagnostic);
          continue;
        }

        if (HaveDifferentTypeConstraints(route1, route2))
        {
          Location location = RouteLocationLookup.FindOrNone(route1, routeLocations);

          Diagnostic diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.OverlappingTypeConstraints,
            location,
            route1.EffectivePattern,
            route2.EffectivePattern);

          diagnostics.Add(diagnostic);
        }
      }
    }

    return [.. diagnostics];
  }

  private static bool HaveDifferentTypeConstraints(RouteDefinition route1, RouteDefinition route2)
  {
    List<ParameterDefinition> params1 = [.. route1.Parameters];
    List<ParameterDefinition> params2 = [.. route2.Parameters];

    if (params1.Count != params2.Count)
      return false;

    for (int i = 0; i < params1.Count; i++)
    {
      ParameterDefinition p1 = params1[i];
      ParameterDefinition p2 = params2[i];

      bool p1HasType = !string.IsNullOrEmpty(p1.TypeConstraint);
      bool p2HasType = !string.IsNullOrEmpty(p2.TypeConstraint);

      if (p1HasType != p2HasType)
      {
        return true;
      }

      if (p1HasType && p2HasType && p1.TypeConstraint != p2.TypeConstraint)
      {
        return true;
      }
    }

    List<OptionDefinition> opts1 = [.. route1.Options];
    List<OptionDefinition> opts2 = [.. route2.Options];

    foreach (OptionDefinition opt1 in opts1)
    {
      OptionDefinition? opt2 = opts2.FirstOrDefault(o =>
        o.LongForm == opt1.LongForm || o.ShortForm == opt1.ShortForm);

      if (opt2 is null)
        continue;

      if (opt1.ExpectsValue && opt2.ExpectsValue)
      {
        bool opt1HasType = !string.IsNullOrEmpty(opt1.TypeConstraint);
        bool opt2HasType = !string.IsNullOrEmpty(opt2.TypeConstraint);

        if (opt1HasType != opt2HasType)
          return true;

        if (opt1HasType && opt2HasType && opt1.TypeConstraint != opt2.TypeConstraint)
          return true;
      }
    }

    return false;
  }

  private static string ComputeRequiredSignature(RouteDefinition route)
  {
    StringBuilder signature = new();

    if (!string.IsNullOrEmpty(route.GroupPrefix))
    {
      signature.Append(route.GroupPrefix);
    }

    foreach (SegmentDefinition segment in route.Segments)
    {
      switch (segment)
      {
        case LiteralDefinition literal:
          if (signature.Length > 0)
            signature.Append(' ');
          signature.Append(literal.Value);
          break;

        case ParameterDefinition param when !param.IsOptional && !param.IsCatchAll:
          if (signature.Length > 0)
            signature.Append(' ');
          signature.Append("{P}");
          break;

        case OptionDefinition option when option.IsFlag && !option.IsOptional && !option.IsFlagBound(route):
          if (signature.Length > 0)
            signature.Append(' ');
          signature.Append(option.LongFormWithPrefix ?? option.ShortFormWithPrefix ?? "--opt");
          break;

        case OptionDefinition option when !option.IsOptional && option.ExpectsValue:
          if (signature.Length > 0)
            signature.Append(' ');
          signature.Append(option.LongFormWithPrefix ?? option.ShortFormWithPrefix ?? "--opt");
          signature.Append(option.ParameterIsOptional ? " {P?}" : " {P}");
          break;

        case EndOfOptionsSeparatorDefinition:
          if (signature.Length > 0)
            signature.Append(' ');
          signature.Append("--");
          break;
      }
    }

    return signature.ToString();
  }

  private static ImmutableArray<Diagnostic> CheckForUnreachableRoutes(
    ImmutableArray<RouteDefinition> routes,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    List<Diagnostic> diagnostics = [];

    Dictionary<string, List<RouteDefinition>> routesByRequiredSignature = [];

    foreach (RouteDefinition route in routes)
    {
      string requiredSig = ComputeRequiredSignature(route);

      if (!routesByRequiredSignature.TryGetValue(requiredSig, out List<RouteDefinition>? group))
      {
        group = [];
        routesByRequiredSignature[requiredSig] = group;
      }

      group.Add(route);
    }

    foreach (KeyValuePair<string, List<RouteDefinition>> entry in routesByRequiredSignature)
    {
      List<RouteDefinition> group = entry.Value;
      if (group.Count < 2)
        continue;

      List<RouteDefinition> sortedGroup = [.. group.OrderByDescending(r => r.ComputedSpecificity)];

      HashSet<string> reportedUnreachable = [];

      for (int i = 0; i < sortedGroup.Count; i++)
      {
        RouteDefinition higherRoute = sortedGroup[i];

        for (int j = i + 1; j < sortedGroup.Count; j++)
        {
          RouteDefinition lowerRoute = sortedGroup[j];

          if (higherRoute.EffectivePattern == lowerRoute.EffectivePattern)
            continue;

          if (reportedUnreachable.Contains(lowerRoute.EffectivePattern))
            continue;

          {
            Location location = RouteLocationLookup.FindOrNone(lowerRoute, routeLocations);

            Location? higherLocation = RouteLocationLookup.Find(higherRoute, routeLocations);

            IEnumerable<Location> additionalLocations = higherLocation is not null
              ? [higherLocation]
              : [];

            string higherLocationString = FormatLocation(higherLocation);

            Diagnostic diagnostic = Diagnostic.Create(
              DiagnosticDescriptors.UnreachableRoute,
              location,
              additionalLocations,
              lowerRoute.EffectivePattern,
              higherRoute.EffectivePattern,
              higherRoute.ComputedSpecificity,
              lowerRoute.ComputedSpecificity,
              higherLocationString);

            diagnostics.Add(diagnostic);
            reportedUnreachable.Add(lowerRoute.EffectivePattern);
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

    FileLinePositionSpan lineSpan = location.GetLineSpan();
    if (!lineSpan.IsValid)
      return "unknown location";

    string filePath = lineSpan.Path;
    int line = lineSpan.StartLinePosition.Line + 1;

    string fileName = Path.GetFileName(filePath);

    return $"{fileName}:{line}";
  }
}
