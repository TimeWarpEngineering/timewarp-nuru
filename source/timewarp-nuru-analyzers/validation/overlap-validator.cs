#region Purpose
// Detects overlapping, duplicate, and unreachable routes (NURU_R001-R003).
#endregion

#region Design
// - Structure signature is a normalized form that ignores parameter names and types, so `get {id:int}`, `get
//   {name:string}` and `get {x}` share one signature; `{id:int?}` keeps its optional marker and `{*args}` its
//   catch-all marker. Routes sharing a signature are checked for duplicates (R002) and type-constraint
//   conflicts (R001). A pair reported by R001 does not need a second diagnostic from R003.
// - Required signature holds only literals, required parameters, required options with values,
//   effectively-required flags and the end-of-options separator. Routes sharing a required signature match
//   the same core inputs and are checked for unreachability (R003).
// - The required signature excludes optional options, bound boolean flags (optional at match time), optional
//   parameters and catch-all parameters.
// - An unbound boolean flag is a route discriminator: `list --all` with no bool parameter must be present to
//   match, so it is part of the required signature and differs from `list {filter?}`.
// - Both signatures include the group prefix, and the structure signature uses the option's long form with
//   its value normalized.
// - Option value syntax omits types, so compare constraints by position before testing for duplicate text.
// - Aliases replace all literals and the group prefix. The declaring route supplies location and dispatch order.
// - A shared required signature only identifies candidates. The earlier route must accept every option form
//   and positional input of the later route before it can shadow that spelling.
// - The matcher claims the route before converting positionals and scalar options. Conversion errors end
//   dispatch. Repeated options check element types while consuming tokens, so their types affect coverage.
// - A bare raw catch-all takes every token. A configuration override before a leading literal can make
//   a prefixed raw route miss while an ordinary route still matches.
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

    List<RouteForm> forms = [];
    foreach (RouteDefinition routeDefinition in routes)
    {
      forms.Add(new(routeDefinition, routeDefinition));
      foreach (string alias in routeDefinition.AliasesEquatableArray)
      {
        RouteDefinition aliasRouteDefinition = routeDefinition with
        {
          GroupPrefix = string.Join(" ", alias.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
          SegmentsEquatableArray = [.. routeDefinition.SegmentsEquatableArray.Where(segmentDefinition => segmentDefinition is not LiteralDefinition)]
        };
        forms.Add(new(routeDefinition, aliasRouteDefinition));
      }
    }

    foreach (IGrouping<string, RouteForm> routeGrouping in forms.GroupBy(routeForm => ComputeStructureSignature(routeForm.PatternRouteDefinition)))
    {
      diagnostics.AddRange(CheckGroupForTypeConflicts([.. routeGrouping], routeLocations));
    }

    foreach (IGrouping<string, RouteForm> routeGrouping in forms.GroupBy(routeForm => ComputeRequiredSignature(routeForm.PatternRouteDefinition)))
    {
      diagnostics.AddRange(CheckForUnreachableRoutes([.. routeGrouping], routeLocations));
    }

    return [.. diagnostics];
  }

  private readonly record struct RouteForm(RouteDefinition SourceRouteDefinition, RouteDefinition PatternRouteDefinition);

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
    List<RouteForm> group,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    List<Diagnostic> diagnostics = [];

    for (int i = 0; i < group.Count; i++)
    {
      for (int j = i + 1; j < group.Count; j++)
      {
        if (ReferenceEquals(group[i].SourceRouteDefinition, group[j].SourceRouteDefinition))
          continue;

        RouteDefinition firstRouteDefinition = group[i].PatternRouteDefinition;
        RouteDefinition secondRouteDefinition = group[j].PatternRouteDefinition;

        if (HaveDifferentTypeConstraints(firstRouteDefinition, secondRouteDefinition))
        {
          diagnostics.Add(Diagnostic.Create(
            DiagnosticDescriptors.OverlappingTypeConstraintsDiagnosticDescriptor,
            RouteLocationLookup.FindOrNone(group[i].SourceRouteDefinition, routeLocations),
            firstRouteDefinition.EffectivePattern,
            secondRouteDefinition.EffectivePattern));
        }
        else if (firstRouteDefinition.EffectivePattern == secondRouteDefinition.EffectivePattern)
        {
          diagnostics.Add(Diagnostic.Create(
            DiagnosticDescriptors.DuplicateRoutePatternDiagnosticDescriptor,
            RouteLocationLookup.FindOrNone(group[i].SourceRouteDefinition, routeLocations),
            firstRouteDefinition.EffectivePattern));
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

    if (opts1.Count != opts2.Count)
      return false;

    for (int i = 0; i < opts1.Count; i++)
    {
      OptionDefinition firstOptionDefinition = opts1[i];
      OptionDefinition secondOptionDefinition = opts2[i];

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

  private static bool Covers(RouteDefinition higherRouteDefinition, RouteDefinition lowerRouteDefinition)
  {
    if (higherRouteDefinition.HasRawCatchAll != lowerRouteDefinition.HasRawCatchAll)
      return Positionals(higherRouteDefinition).FirstOrDefault() is ParameterDefinition { IsRaw: true };

    foreach (OptionDefinition optionDefinition in lowerRouteDefinition.Options)
    {
      if (!higherRouteDefinition.Options.Any(candidateOptionDefinition =>
        (optionDefinition.LongForm is null || candidateOptionDefinition.LongForm == optionDefinition.LongForm) &&
        (optionDefinition.ShortForm is null || candidateOptionDefinition.ShortForm == optionDefinition.ShortForm) &&
        candidateOptionDefinition.ExpectsValue == optionDefinition.ExpectsValue &&
        (!optionDefinition.ParameterIsOptional || candidateOptionDefinition.ParameterIsOptional) &&
        (!optionDefinition.IsRepeated || candidateOptionDefinition.IsRepeated) &&
        (!candidateOptionDefinition.IsRepeated || AcceptsType(candidateOptionDefinition.TypeConstraint, optionDefinition.TypeConstraint))))
      {
        return false;
      }
    }

    using IEnumerator<SegmentDefinition> positionEnumerator = Positionals(higherRouteDefinition).GetEnumerator();
    foreach (SegmentDefinition segmentDefinition in Positionals(lowerRouteDefinition))
    {
      if (!positionEnumerator.MoveNext())
        return false;

      if (positionEnumerator.Current is ParameterDefinition { IsCatchAll: true })
        return true;

      if (positionEnumerator.Current is ParameterDefinition parameterDefinition && segmentDefinition is ParameterDefinition otherParameterDefinition)
      {
        if (otherParameterDefinition.IsCatchAll || (otherParameterDefinition.IsOptional && !parameterDefinition.IsOptional))
        {
          return false;
        }
      }
      else if (positionEnumerator.Current is LiteralDefinition literalDefinition && segmentDefinition is LiteralDefinition otherLiteralDefinition)
      {
        if (literalDefinition.Value != otherLiteralDefinition.Value)
          return false;
      }
      else if (positionEnumerator.Current is not EndOfOptionsSeparatorDefinition || segmentDefinition is not EndOfOptionsSeparatorDefinition)
      {
        return false;
      }
    }

    return true;

    static bool AcceptsType(string? first, string? second) =>
      string.IsNullOrEmpty(first) || first == "string" || first == second;

    static IEnumerable<SegmentDefinition> Positionals(RouteDefinition routeDefinition)
    {
      if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
      {
        foreach (string word in routeDefinition.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries))
          yield return new LiteralDefinition(0, word);
      }

      foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
      {
        if (segmentDefinition is not OptionDefinition)
          yield return segmentDefinition;
      }
    }
  }

  private static ImmutableArray<Diagnostic> CheckForUnreachableRoutes(
    List<RouteForm> group,
    IReadOnlyDictionary<string, Location> routeLocations)
  {
    if (group.Count < 2)
      return [];

    List<Diagnostic> diagnostics = [];
    List<RouteForm> sortedGroup = [.. group.OrderByDescending(routeForm => routeForm.SourceRouteDefinition.ComputedSpecificity)];
    HashSet<string> reportedUnreachable = [];

    for (int i = 0; i < sortedGroup.Count; i++)
    {
      RouteForm higherRouteForm = sortedGroup[i];
      for (int j = i + 1; j < sortedGroup.Count; j++)
      {
        RouteForm lowerRouteForm = sortedGroup[j];
        if (ReferenceEquals(higherRouteForm.SourceRouteDefinition, lowerRouteForm.SourceRouteDefinition) ||
            higherRouteForm.PatternRouteDefinition.EffectivePattern == lowerRouteForm.PatternRouteDefinition.EffectivePattern ||
            reportedUnreachable.Contains(lowerRouteForm.PatternRouteDefinition.EffectivePattern) ||
            !Covers(higherRouteForm.PatternRouteDefinition, lowerRouteForm.PatternRouteDefinition))
        {
          continue;
        }

        if (ComputeStructureSignature(higherRouteForm.PatternRouteDefinition) == ComputeStructureSignature(lowerRouteForm.PatternRouteDefinition) &&
            HaveDifferentTypeConstraints(higherRouteForm.PatternRouteDefinition, lowerRouteForm.PatternRouteDefinition))
        {
          continue;
        }

        Location location = RouteLocationLookup.FindOrNone(lowerRouteForm.SourceRouteDefinition, routeLocations);
        Location? higherLocation = RouteLocationLookup.Find(higherRouteForm.SourceRouteDefinition, routeLocations);
        IEnumerable<Location> additionalLocations = higherLocation is not null ? [higherLocation] : [];

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.UnreachableRouteDiagnosticDescriptor,
          location,
          additionalLocations,
          lowerRouteForm.PatternRouteDefinition.EffectivePattern,
          higherRouteForm.PatternRouteDefinition.EffectivePattern,
          higherRouteForm.SourceRouteDefinition.ComputedSpecificity,
          lowerRouteForm.SourceRouteDefinition.ComputedSpecificity,
          FormatLocation(higherLocation)));
        reportedUnreachable.Add(lowerRouteForm.PatternRouteDefinition.EffectivePattern);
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
