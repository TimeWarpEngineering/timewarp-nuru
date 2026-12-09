#region Purpose
// Validates semantic correctness of route patterns that are syntactically valid.
#endregion

#region Design
// Validation is one pass to collect segments, then independent rules, each reporting its own error
// kind: duplicate parameter names across positional and option parameters, reported on the second
// occurrence; optional parameter before a required one, only the first occurrence reported;
// consecutive optional positionals; positional segments after a catch-all; options after the
// end-of-options separator and a separator not followed by a catch-all; duplicate option aliases,
// short and long; catch-all mixed with optional parameters; and a raw catch-all, which may share its
// route with leading literals only. Options, literals and the separator break a run of positional
// parameters, so the ordering rules only compare parameters in the same positional sequence.
// Errors keep the option itself, not just its parameter, for better messages. Returns null when valid.
#endregion

namespace TimeWarp.Nuru;

internal sealed class SemanticValidator
{
  public static IReadOnlyList<SemanticError>? Validate(Syntax ast)
  {
    ArgumentNullException.ThrowIfNull(ast);

    List<SemanticError> semanticErrors = [];
    ValidationContext context = new();

    CollectSegmentMetadata(ast, context);

    ValidateDuplicateParameters(context, semanticErrors);
    ValidateOptionalBeforeRequired(context, semanticErrors);
    ValidateConsecutiveOptionalParameters(context, semanticErrors);
    ValidateCatchAllPosition(context, semanticErrors);
    ValidateEndOfOptionsSeparator(context, semanticErrors);
    ValidateDuplicateOptionAliases(context, semanticErrors);
    ValidateMixedCatchAllWithOptional(context, semanticErrors);
    ValidateRawCatchAllAlone(context, semanticErrors);

    return semanticErrors.Count > 0 ? [.. semanticErrors] : null;
  }

  private static void CollectSegmentMetadata(Syntax ast, ValidationContext context)
  {
    for (int i = 0; i < ast.Segments.Count; i++)
    {
      SegmentSyntax segment = ast.Segments[i];
      context.AllSegments.Add(segment);

      switch (segment)
      {
        case ParameterSyntax param:
          context.Parameters.Add(param);

          if (!context.ParametersByName.TryGetValue(param.Name, out List<SegmentSyntax>? list))
          {
            list = [];
            context.ParametersByName[param.Name] = list;
          }

          list.Add(param);

          if (param.IsOptional && !param.IsCatchAll)
            context.HasOptionalParameters = true;
          if (param.IsCatchAll)
            context.HasCatchAllParameter = true;
          break;

        case OptionSyntax option:
          context.Options.Add(option);

          if (option.Parameter is not null)
          {
            if (!context.ParametersByName.TryGetValue(option.Parameter.Name, out List<SegmentSyntax>? paramList))
            {
              paramList = [];
              context.ParametersByName[option.Parameter.Name] = paramList;
            }

            paramList.Add(option);
          }

          break;

        case LiteralSyntax literal:
          context.Literals.Add(literal);
          break;

        case EndOfOptionsSyntax:
          context.EndOfOptionsIndex = i;
          break;
      }
    }
  }

  private static void ValidateDuplicateParameters(ValidationContext context, List<SemanticError> semanticErrors)
  {
    foreach (KeyValuePair<string, List<SegmentSyntax>> kvp in context.ParametersByName)
    {
      if (kvp.Value.Count > 1)
      {
        SegmentSyntax second = kvp.Value[1];

        semanticErrors.Add(new DuplicateParameterNamesError(
          second.Position,
          second.Length,
          kvp.Key));
      }
    }
  }

  private static void ValidateOptionalBeforeRequired(ValidationContext context, List<SemanticError> semanticErrors)
  {
    bool foundOptional = false;
    ParameterSyntax? lastOptionalParam = null;

    foreach (SegmentSyntax segment in context.AllSegments)
    {
      if (segment is ParameterSyntax param && !param.IsCatchAll)
      {
        if (param.IsOptional)
        {
          foundOptional = true;
          lastOptionalParam = param;
        }
        else if (foundOptional)
        {
          semanticErrors.Add(new OptionalBeforeRequiredError(
            lastOptionalParam!.Position,
            lastOptionalParam.Length,
            lastOptionalParam.Name,
            param.Name));
          break;
        }
      }
      else if (segment is OptionSyntax || segment is LiteralSyntax || segment is EndOfOptionsSyntax)
      {
        foundOptional = false;
        lastOptionalParam = null;
      }
    }
  }

  private static void ValidateConsecutiveOptionalParameters(ValidationContext context, List<SemanticError> semanticErrors)
  {
    ParameterSyntax? lastOptionalParam = null;

    foreach (SegmentSyntax segment in context.AllSegments)
    {
      if (segment is ParameterSyntax param)
      {
        if (param.IsOptional && !param.IsCatchAll)
        {
          if (lastOptionalParam is not null)
          {
            semanticErrors.Add(new ConflictingOptionalParametersError(
              param.Position,
              param.Length,
              [lastOptionalParam.Name, param.Name]));
          }

          lastOptionalParam = param;
        }
        else
        {
          lastOptionalParam = null;
        }
      }
      else if (segment is OptionSyntax || segment is LiteralSyntax || segment is EndOfOptionsSyntax)
      {
        lastOptionalParam = null;
      }
    }
  }

  private static void ValidateCatchAllPosition(ValidationContext context, List<SemanticError> semanticErrors)
  {
    for (int i = 0; i < context.AllSegments.Count; i++)
    {
      if (context.AllSegments[i] is ParameterSyntax param && param.IsCatchAll)
      {
        for (int j = i + 1; j < context.AllSegments.Count; j++)
        {
          SegmentSyntax nextSegment = context.AllSegments[j];

          bool isPositional = nextSegment is ParameterSyntax ||
            (nextSegment is LiteralSyntax);

          if (isPositional)
          {
            string followingSegmentDescription = nextSegment switch
            {
              ParameterSyntax p => p.Name,
              LiteralSyntax l => $"'{l.Value}'",
              _ => nextSegment.GetType().Name
            };

            semanticErrors.Add(new CatchAllNotAtEndError(
              param.Position,
              param.Length,
              param.Name,
              followingSegmentDescription));
            break;
          }
        }
      }
    }
  }

  private static void ValidateEndOfOptionsSeparator(ValidationContext context, List<SemanticError> semanticErrors)
  {
    if (context.EndOfOptionsIndex is null)
      return;

    int index = context.EndOfOptionsIndex.Value;
    SegmentSyntax separator = context.AllSegments[index];

    for (int i = index + 1; i < context.AllSegments.Count; i++)
    {
      if (context.AllSegments[i] is OptionSyntax option)
      {
        semanticErrors.Add(new OptionsAfterEndOfOptionsSeparatorError(
          option.Position,
          option.Length,
          option.LongForm ?? $"-{option.ShortForm}"));
      }
    }

    if (index == context.AllSegments.Count - 1)
    {
      semanticErrors.Add(new InvalidEndOfOptionsSeparatorError(
        separator.Position,
        separator.Length,
        "must be followed by a catch-all parameter"));
    }
    else if (index + 1 < context.AllSegments.Count)
    {
      SegmentSyntax nextSegment = context.AllSegments[index + 1];
      if (!(nextSegment is ParameterSyntax nextParam) || !nextParam.IsCatchAll)
      {
        semanticErrors.Add(new InvalidEndOfOptionsSeparatorError(
          separator.Position,
          separator.Length,
          "must be followed by a catch-all parameter"));
      }
    }
  }

  private static void ValidateDuplicateOptionAliases(ValidationContext context, List<SemanticError> semanticErrors)
  {
    Dictionary<string, OptionSyntax> shortSeen = [];
    Dictionary<string, OptionSyntax> longSeen = [];

    foreach (OptionSyntax option in context.Options)
    {
      if (option.ShortForm is not null)
      {
        if (shortSeen.TryGetValue(option.ShortForm, out OptionSyntax? existing))
        {
          semanticErrors.Add(new DuplicateOptionAliasError(
            option.Position,
            option.Length,
            option.ShortForm,
            [existing.LongForm ?? existing.ShortForm!],
            IsLongForm: false));
        }
        else
        {
          shortSeen[option.ShortForm] = option;
        }
      }

      if (option.LongForm is not null)
      {
        if (longSeen.TryGetValue(option.LongForm, out OptionSyntax? existing))
        {
          semanticErrors.Add(new DuplicateOptionAliasError(
            option.Position,
            option.Length,
            option.LongForm,
            [existing.LongForm ?? existing.ShortForm ?? option.LongForm],
            IsLongForm: true));
        }
        else
        {
          longSeen[option.LongForm] = option;
        }
      }
    }
  }

  private static void ValidateMixedCatchAllWithOptional(ValidationContext context, List<SemanticError> semanticErrors)
  {
    if (context.HasOptionalParameters && context.HasCatchAllParameter)
    {
      ParameterSyntax? catchAllParam = context.Parameters.FirstOrDefault(p => p.IsCatchAll) ??
      throw new InvalidOperationException
      ("Internal error: HasCatchAllParameter is true but no catch-all parameter found in context");

      List<string> optionalParams = [.. context.Parameters.Where(p => p.IsOptional && !p.IsCatchAll).Select(p => p.Name)];

      semanticErrors.Add(new MixedCatchAllWithOptionalError(
        catchAllParam.Position,
        catchAllParam.Length,
        catchAllParam.Name,
        optionalParams));
    }
  }

  private static void ValidateRawCatchAllAlone(ValidationContext context, List<SemanticError> semanticErrors)
  {
    foreach (ParameterSyntax parameter in context.Parameters)
    {
      if (!parameter.IsRaw)
        continue;

      bool hasOtherParameter = false;
      foreach (ParameterSyntax other in context.Parameters)
      {
        if (!ReferenceEquals(other, parameter))
        {
          hasOtherParameter = true;
          break;
        }
      }

      if (hasOtherParameter || context.Options.Count > 0 || context.EndOfOptionsIndex is not null || parameter.Type is not null)
      {
        semanticErrors.Add(new RawCatchAllNotAloneError(
          parameter.Position,
          parameter.Length,
          parameter.Name));
      }
    }
  }
}
