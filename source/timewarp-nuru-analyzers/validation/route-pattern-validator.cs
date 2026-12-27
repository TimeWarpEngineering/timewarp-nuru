#region Purpose
// Report pattern errors on the completed route, including collisions in generated C# names.
#endregion

#region Design
// Every route emits matcher locals. Only delegate and method handlers also emit command
// properties. Check each scope separately because endpoints supply their own properties.
#endregion

namespace TimeWarp.Nuru.Validation;

internal sealed class RoutePatternValidator(Location location, List<Diagnostic> diagnostics) : PatternRules<SegmentDefinition>
{
  private SegmentDefinition? DuplicateSegmentDefinition;

  public bool IsValid(RouteDefinition routeDefinition)
  {
    int before = diagnostics.Count;
    HashSet<string> locals = [];
    HashSet<string>? members = CommandClassEmitter.HasCommandClass(routeDefinition) ? [] : null;
    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      string? local = null;
      string? member = null;
      switch (segmentDefinition)
      {
        case ParameterDefinition parameterDefinition:
          Parameter(parameterDefinition, parameterDefinition.Name, parameterDefinition.IsOptional, parameterDefinition.IsCatchAll, parameterDefinition.IsRaw, parameterDefinition.HasTypeConstraint);
          local = parameterDefinition.CamelCaseName;
          if (members is not null)
            member = CommandClassEmitter.GetParameterPropertyName(parameterDefinition);
          break;
        case LiteralDefinition literalDefinition:
          Literal(literalDefinition.Value);
          break;
        case OptionDefinition optionDefinition:
          Option(optionDefinition, optionDefinition.LongForm, optionDefinition.ShortForm, optionDefinition.ParameterName);
          local = RouteMatcherEmitter.GetOptionLocalName(optionDefinition);
          if (members is not null)
            member = CommandClassEmitter.GetOptionPropertyName(optionDefinition);
          break;
        case EndOfOptionsSeparatorDefinition:
          Separator(segmentDefinition);
          break;
      }

      if (local is not null && !locals.Add(local) && !ReferenceEquals(DuplicateSegmentDefinition, segmentDefinition))
        Duplicate(segmentDefinition, local);
      if (member is not null && members?.Add(member) == false && !ReferenceEquals(DuplicateSegmentDefinition, segmentDefinition))
        Duplicate(segmentDefinition, member);
    }

    Finish();
    return before == diagnostics.Count;
  }

  protected override void Duplicate(SegmentDefinition segment, string name)
  {
    DuplicateSegmentDefinition = segment;
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.DuplicateParameterNamesDiagnosticDescriptor, location, name));
  }

  protected override void Conflicting(SegmentDefinition segment, string first, string second) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.ConflictingOptionalParametersDiagnosticDescriptor, location, $"{first}, {second}"));

  protected override void FollowingCatchAll(SegmentDefinition segment, string name, string following) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.CatchAllNotAtEndDiagnosticDescriptor, location, name, following));

  protected override void Mixed(SegmentDefinition segment, string name, List<string> optionalNames) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.MixedCatchAllWithOptionalDiagnosticDescriptor, location, string.Join(", ", optionalNames), name));

  protected override void Alias(SegmentDefinition segment, string alias, string existing, bool isLongForm) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.DuplicateOptionAliasDiagnosticDescriptor, location, alias, existing));

  protected override void Required(SegmentDefinition segment, string optional, string required) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.OptionalBeforeRequiredDiagnosticDescriptor, location, optional, required));

  protected override void InvalidSeparator(SegmentDefinition segment, string reason) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.InvalidEndOfOptionsSeparatorDiagnosticDescriptor, location, reason));

  protected override void LateOption(SegmentDefinition segment, string option) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.OptionsAfterEndOfOptionsSeparatorDiagnosticDescriptor, location, option));

  protected override void Raw(SegmentDefinition segment, string name) =>
    diagnostics.Add(Diagnostic.Create(DiagnosticDescriptors.RawCatchAllNotAloneDiagnosticDescriptor, location, name));
}
