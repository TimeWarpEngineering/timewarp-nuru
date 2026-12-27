#region Purpose
// Preserve the public PatternParser error types and the span of each offending segment.
#endregion

#region Design
// Generator extraction requests syntax only and applies PatternRules to the completed route.
#endregion

namespace TimeWarp.Nuru;

internal sealed class PatternErrors : PatternRules<SegmentSyntax>
{
  private readonly List<SemanticError> Errors = [];

  public IReadOnlyList<SemanticError>? Collect(Syntax syntax)
  {
    foreach (SegmentSyntax segmentSyntax in syntax.Segments)
    {
      switch (segmentSyntax)
      {
        case ParameterSyntax parameterSyntax:
          Parameter(parameterSyntax, parameterSyntax.Name, parameterSyntax.IsOptional, parameterSyntax.IsCatchAll, parameterSyntax.IsRaw, parameterSyntax.Type is not null);
          break;
        case LiteralSyntax literalSyntax:
          Literal(literalSyntax.Value);
          break;
        case OptionSyntax optionSyntax:
          Option(optionSyntax, optionSyntax.LongForm, optionSyntax.ShortForm, optionSyntax.ParameterSyntax?.Name);
          break;
        case EndOfOptionsSyntax:
          Separator(segmentSyntax);
          break;
      }
    }

    Finish();
    return Errors.Count == 0 ? null : Errors;
  }

  protected override void Duplicate(SegmentSyntax segment, string name) =>
    Errors.Add(new DuplicateParameterNamesError(segment.Position, segment.Length, name));

  protected override void Conflicting(SegmentSyntax segment, string first, string second) =>
    Errors.Add(new ConflictingOptionalParametersError(segment.Position, segment.Length, [first, second]));

  protected override void FollowingCatchAll(SegmentSyntax segment, string name, string following) =>
    Errors.Add(new CatchAllNotAtEndError(segment.Position, segment.Length, name, following));

  protected override void Mixed(SegmentSyntax segment, string name, List<string> optionalNames) =>
    Errors.Add(new MixedCatchAllWithOptionalError(segment.Position, segment.Length, name, optionalNames));

  protected override void Alias(SegmentSyntax segment, string alias, string existing, bool isLongForm) =>
    Errors.Add(new DuplicateOptionAliasError(segment.Position, segment.Length, alias, [existing], isLongForm));

  protected override void Required(SegmentSyntax segment, string optional, string required) =>
    Errors.Add(new OptionalBeforeRequiredError(segment.Position, segment.Length, optional, required));

  protected override void InvalidSeparator(SegmentSyntax segment, string reason) =>
    Errors.Add(new InvalidEndOfOptionsSeparatorError(segment.Position, segment.Length, reason));

  protected override void LateOption(SegmentSyntax segment, string option) =>
    Errors.Add(new OptionsAfterEndOfOptionsSeparatorError(segment.Position, segment.Length, option));

  protected override void Raw(SegmentSyntax segment, string name) =>
    Errors.Add(new RawCatchAllNotAloneError(segment.Position, segment.Length, name));
}
