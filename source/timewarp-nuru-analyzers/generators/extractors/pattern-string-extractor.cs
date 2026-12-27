#region Purpose
// Extracts route segments from pattern strings using the existing PatternParser.
#endregion

#region Design
// Integrates with timewarp-nuru-parsing project:
// - Parses mini-language pattern strings like "deploy {env|Target} --force,-f|Skip"
// - Converts Syntax nodes (LiteralSyntax, ParameterSyntax, OptionSyntax) to SegmentDefinitions
// - Handles both simple patterns ("status") and complex patterns with parameters/options
// - An invalid pattern yields no fallback segments: it must not become a route. Parse errors are returned
//   instead.
// - The Syntax tree is used directly (not only TryParse output) because it carries the full type constraints.
// - Type constraints resolve through the shared TypeConversionMap; unknown constraints (custom converters)
//   fall back to the constraint text, and nullable constraints like "int?" are handled.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed record PatternParseResult(
  ImmutableArray<SegmentDefinition> Segments,
  IReadOnlyList<ParseError>? ParseErrors,
  IReadOnlyList<SemanticError>? SemanticErrors)
{
  public bool Success => (ParseErrors is null || ParseErrors.Count == 0) &&
                         (SemanticErrors is null || SemanticErrors.Count == 0);

  public static PatternParseResult Ok(ImmutableArray<SegmentDefinition> segments) =>
    new(segments, null, null);

  public static PatternParseResult Failed(
    ImmutableArray<SegmentDefinition> segments,
    IReadOnlyList<ParseError>? parseErrors,
    IReadOnlyList<SemanticError>? semanticErrors) =>
    new(segments, parseErrors, semanticErrors);
}

internal static class PatternStringExtractor
{
  public static ImmutableArray<SegmentDefinition> ExtractSegments(string pattern)
  {
    PatternParseResult patternParseResult = ExtractSegmentsWithErrors(pattern);
    return patternParseResult.Segments;
  }

  public static PatternParseResult ExtractSegmentsWithErrors(string pattern)
  {
    if (string.IsNullOrWhiteSpace(pattern))
      return PatternParseResult.Ok([]);

    bool success = PatternParser.TryParse(
      pattern,
      out _,
      out IReadOnlyList<ParseError>? parseErrors,
      out IReadOnlyList<SemanticError>? semanticErrors);

    if (!success)
    {
      return PatternParseResult.Failed(
        [],
        parseErrors,
        semanticErrors);
    }

    Parser parser = new();
    ParseResult<Syntax> parseResult = parser.Parse(pattern);

    if (!parseResult.Success || parseResult.Value is null)
    {
      return PatternParseResult.Failed(
        [],
        parseErrors,
        semanticErrors);
    }

    ImmutableArray<SegmentDefinition> segments = ConvertSyntaxSegments(parseResult.Value.Segments);
    return PatternParseResult.Ok(segments);
  }

  private static ImmutableArray<SegmentDefinition> ConvertSyntaxSegments(IReadOnlyList<SegmentSyntax> segments)
  {
    ImmutableArray<SegmentDefinition>.Builder builder = ImmutableArray.CreateBuilder<SegmentDefinition>(segments.Count);

    for (int i = 0; i < segments.Count; i++)
    {
      SegmentDefinition? convertedSegmentDefinition = ConvertSyntaxSegment(segments[i], i);
      if (convertedSegmentDefinition is not null)
        builder.Add(convertedSegmentDefinition);
    }

    return builder.ToImmutable();
  }

  private static SegmentDefinition? ConvertSyntaxSegment(SegmentSyntax segmentSyntax, int position)
  {
    return segmentSyntax switch
    {
      LiteralSyntax literalSyntax => new LiteralDefinition(position, literalSyntax.Value),
      ParameterSyntax parameterSyntax => new ParameterDefinition(
        Position: position,
        Name: parameterSyntax.Name,
        TypeConstraint: parameterSyntax.Type,
        Description: parameterSyntax.Description,
        IsOptional: parameterSyntax.IsOptional,
        IsCatchAll: parameterSyntax.IsCatchAll,
        ResolvedClrTypeName: ResolveClrTypeName(parameterSyntax.Type),
        IsRaw: parameterSyntax.IsRaw),
      OptionSyntax optionSyntax => new OptionDefinition(
        Position: position,
        LongForm: optionSyntax.LongForm,
        ShortForm: optionSyntax.ShortForm,
        ParameterName: optionSyntax.ParameterSyntax?.Name,
        TypeConstraint: optionSyntax.ParameterSyntax?.Type,
        Description: optionSyntax.Description ?? optionSyntax.ParameterSyntax?.Description,
        ExpectsValue: optionSyntax.ParameterSyntax is not null,
        IsOptional: optionSyntax.IsOptional,
        IsRepeated: optionSyntax.ParameterSyntax?.IsRepeated ?? false,
        ParameterIsOptional: optionSyntax.ParameterSyntax?.IsOptional ?? false,
        ResolvedClrTypeName: ResolveClrTypeName(optionSyntax.ParameterSyntax?.Type)),
      EndOfOptionsSyntax => new EndOfOptionsSeparatorDefinition(position),
      _ => null
    };
  }

  private static string? ResolveClrTypeName(string? typeConstraint)
  {
    if (string.IsNullOrEmpty(typeConstraint))
      return null;

    bool isNullable = typeConstraint.EndsWith('?', StringComparison.Ordinal);
    string baseType = isNullable ? typeConstraint[..^1] : typeConstraint;

    string? resolvedBase = TypeConversionMap.GetClrTypeName(baseType);

    resolvedBase ??= $"global::{baseType}";

    return isNullable ? $"{resolvedBase}?" : resolvedBase;
  }

  public static ImmutableArray<ParameterBinding> BuildBindings
  (
    ImmutableArray<SegmentDefinition> segments,
    ImmutableArray<(string Name, string TypeName, bool IsOptional, bool IsEnumType)> handlerParameters
  )
  {
    ImmutableArray<ParameterBinding>.Builder bindingsBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();

    foreach ((string paramName, string typeName, bool isOptional, bool isEnumType) in handlerParameters)
    {
      string paramNameLower = paramName.ToLowerInvariant();

      ParameterBinding? parameterBinding = TryBindParameter(segments, paramName, paramNameLower, typeName, isOptional, isEnumType);
      if (parameterBinding is not null)
        bindingsBuilder.Add(parameterBinding);
    }

    return bindingsBuilder.ToImmutable();
  }

  private static ParameterBinding? TryBindParameter
  (
    ImmutableArray<SegmentDefinition> segments,
    string paramName,
    string paramNameLower,
    string typeName,
    bool isOptional,
    bool isEnumType
  )
  {
    foreach (SegmentDefinition segmentDefinition in segments)
    {
      switch (segmentDefinition)
      {
        case ParameterDefinition parameterDefinition
          when string.Equals(parameterDefinition.Name, paramNameLower, StringComparison.OrdinalIgnoreCase):
          if (parameterDefinition.IsCatchAll)
          {
            return ParameterBinding.FromCatchAll(paramName, typeName, parameterDefinition.Name);
          }

          return ParameterBinding.FromParameter(
            parameterName: paramName,
            typeName: typeName,
            segmentName: parameterDefinition.Name,
            isOptional: isOptional || parameterDefinition.IsOptional,
            requiresConversion: typeName != "global::System.String",
            isEnumType: isEnumType);

        case OptionDefinition optionDefinition
          when string.Equals(optionDefinition.LongForm, paramNameLower, StringComparison.OrdinalIgnoreCase)
            || string.Equals(optionDefinition.ShortForm, paramNameLower, StringComparison.OrdinalIgnoreCase)
            || string.Equals(CSharpIdentifierUtils.ToCamelCase(optionDefinition.LongForm ?? ""), paramName, StringComparison.OrdinalIgnoreCase):
          string optionName = optionDefinition.LongForm ?? optionDefinition.ShortForm!;
          if (optionDefinition.IsFlag)
          {
            return ParameterBinding.FromFlag(paramName, optionName);
          }

          return ParameterBinding.FromOption(
            parameterName: paramName,
            typeName: typeName,
            optionName: optionName,
            isOptional: isOptional || optionDefinition.IsOptional,
            isArray: optionDefinition.IsRepeated,
            requiresConversion: typeName != "global::System.String",
            isEnumType: isEnumType);

        case OptionDefinition optionDefinition
          when optionDefinition.ParameterName is not null &&
               string.Equals(optionDefinition.ParameterName, paramNameLower, StringComparison.OrdinalIgnoreCase):
          return ParameterBinding.FromOption(
            parameterName: paramName,
            typeName: typeName,
            optionName: optionDefinition.LongForm ?? optionDefinition.ShortForm!,
            isOptional: isOptional || optionDefinition.ParameterIsOptional,
            isArray: optionDefinition.IsRepeated,
            requiresConversion: typeName != "global::System.String",
            isEnumType: isEnumType);
      }
    }

    return null;
  }

}
