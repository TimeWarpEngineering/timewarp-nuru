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
  public static IReadOnlyList<SemanticError>? Validate(Syntax syntax)
  {
    ArgumentNullException.ThrowIfNull(syntax);

    List<SemanticError> semanticErrors = [];
    ValidationContext validationContext = new();

    CollectSegmentMetadata(syntax, validationContext);

    ValidateDuplicateParameters(validationContext, semanticErrors);
    ValidateOptionalBeforeRequired(validationContext, semanticErrors);
    ValidateConsecutiveOptionalParameters(validationContext, semanticErrors);
    ValidateCatchAllPosition(validationContext, semanticErrors);
    ValidateEndOfOptionsSeparator(validationContext, semanticErrors);
    ValidateDuplicateOptionAliases(validationContext, semanticErrors);
    ValidateMixedCatchAllWithOptional(validationContext, semanticErrors);
    ValidateRawCatchAllAlone(validationContext, semanticErrors);

    return semanticErrors.Count > 0 ? [.. semanticErrors] : null;
  }

  private static void CollectSegmentMetadata(Syntax syntax, ValidationContext validationContext)
  {
    for (int i = 0; i < syntax.Segments.Count; i++)
    {
      SegmentSyntax segmentSyntax = syntax.Segments[i];
      validationContext.AllSegments.Add(segmentSyntax);

      switch (segmentSyntax)
      {
        case ParameterSyntax parameterSyntax:
          validationContext.Parameters.Add(parameterSyntax);

          if (!validationContext.ParametersByName.TryGetValue(parameterSyntax.Name, out List<SegmentSyntax>? list))
          {
            list = [];
            validationContext.ParametersByName[parameterSyntax.Name] = list;
          }

          list.Add(parameterSyntax);

          if (parameterSyntax.IsOptional && !parameterSyntax.IsCatchAll)
            validationContext.HasOptionalParameters = true;
          if (parameterSyntax.IsCatchAll)
            validationContext.HasCatchAllParameter = true;
          break;

        case OptionSyntax optionSyntax:
          validationContext.Options.Add(optionSyntax);

          if (optionSyntax.ParameterSyntax is not null)
          {
            if (!validationContext.ParametersByName.TryGetValue(optionSyntax.ParameterSyntax.Name, out List<SegmentSyntax>? paramList))
            {
              paramList = [];
              validationContext.ParametersByName[optionSyntax.ParameterSyntax.Name] = paramList;
            }

            paramList.Add(optionSyntax);
          }

          break;

        case LiteralSyntax literalSyntax:
          validationContext.Literals.Add(literalSyntax);
          break;

        case EndOfOptionsSyntax:
          validationContext.EndOfOptionsIndex = i;
          break;
      }
    }
  }

  private static void ValidateDuplicateParameters(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    foreach (KeyValuePair<string, List<SegmentSyntax>> keyValuePair in validationContext.ParametersByName)
    {
      if (keyValuePair.Value.Count > 1)
      {
        SegmentSyntax secondSegmentSyntax = keyValuePair.Value[1];

        semanticErrors.Add(new DuplicateParameterNamesError(
          secondSegmentSyntax.Position,
          secondSegmentSyntax.Length,
          keyValuePair.Key));
      }
    }
  }

  private static void ValidateOptionalBeforeRequired(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    bool foundOptional = false;
    ParameterSyntax? lastOptionalParameterSyntax = null;

    foreach (SegmentSyntax segmentSyntax in validationContext.AllSegments)
    {
      if (segmentSyntax is ParameterSyntax parameterSyntax && !parameterSyntax.IsCatchAll)
      {
        if (parameterSyntax.IsOptional)
        {
          foundOptional = true;
          lastOptionalParameterSyntax = parameterSyntax;
        }
        else if (foundOptional)
        {
          semanticErrors.Add(new OptionalBeforeRequiredError(
            lastOptionalParameterSyntax!.Position,
            lastOptionalParameterSyntax.Length,
            lastOptionalParameterSyntax.Name,
            parameterSyntax.Name));
          break;
        }
      }
      else if (segmentSyntax is OptionSyntax || segmentSyntax is LiteralSyntax || segmentSyntax is EndOfOptionsSyntax)
      {
        foundOptional = false;
        lastOptionalParameterSyntax = null;
      }
    }
  }

  private static void ValidateConsecutiveOptionalParameters(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    ParameterSyntax? lastOptionalParameterSyntax = null;

    foreach (SegmentSyntax segmentSyntax in validationContext.AllSegments)
    {
      if (segmentSyntax is ParameterSyntax parameterSyntax)
      {
        if (parameterSyntax.IsOptional && !parameterSyntax.IsCatchAll)
        {
          if (lastOptionalParameterSyntax is not null)
          {
            semanticErrors.Add(new ConflictingOptionalParametersError(
              parameterSyntax.Position,
              parameterSyntax.Length,
              [lastOptionalParameterSyntax.Name, parameterSyntax.Name]));
          }

          lastOptionalParameterSyntax = parameterSyntax;
        }
        else
        {
          lastOptionalParameterSyntax = null;
        }
      }
      else if (segmentSyntax is OptionSyntax || segmentSyntax is LiteralSyntax || segmentSyntax is EndOfOptionsSyntax)
      {
        lastOptionalParameterSyntax = null;
      }
    }
  }

  private static void ValidateCatchAllPosition(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    for (int i = 0; i < validationContext.AllSegments.Count; i++)
    {
      if (validationContext.AllSegments[i] is ParameterSyntax parameterSyntax && parameterSyntax.IsCatchAll)
      {
        for (int j = i + 1; j < validationContext.AllSegments.Count; j++)
        {
          SegmentSyntax nextSegmentSyntax = validationContext.AllSegments[j];

          bool isPositional = nextSegmentSyntax is ParameterSyntax ||
            (nextSegmentSyntax is LiteralSyntax);

          if (isPositional)
          {
            string followingSegmentDescription = nextSegmentSyntax switch
            {
              ParameterSyntax followingParameterSyntax => followingParameterSyntax.Name,
              LiteralSyntax followingLiteralSyntax => $"'{followingLiteralSyntax.Value}'",
              _ => nextSegmentSyntax.GetType().Name
            };

            semanticErrors.Add(new CatchAllNotAtEndError(
              parameterSyntax.Position,
              parameterSyntax.Length,
              parameterSyntax.Name,
              followingSegmentDescription));
            break;
          }
        }
      }
    }
  }

  private static void ValidateEndOfOptionsSeparator(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    if (validationContext.EndOfOptionsIndex is null)
      return;

    int index = validationContext.EndOfOptionsIndex.Value;
    SegmentSyntax separatorSegmentSyntax = validationContext.AllSegments[index];

    for (int i = index + 1; i < validationContext.AllSegments.Count; i++)
    {
      if (validationContext.AllSegments[i] is OptionSyntax optionSyntax)
      {
        semanticErrors.Add(new OptionsAfterEndOfOptionsSeparatorError(
          optionSyntax.Position,
          optionSyntax.Length,
          optionSyntax.LongForm ?? $"-{optionSyntax.ShortForm}"));
      }
    }

    if (index == validationContext.AllSegments.Count - 1)
    {
      semanticErrors.Add(new InvalidEndOfOptionsSeparatorError(
        separatorSegmentSyntax.Position,
        separatorSegmentSyntax.Length,
        "must be followed by a catch-all parameter"));
    }
    else if (index + 1 < validationContext.AllSegments.Count)
    {
      SegmentSyntax nextSegmentSyntax = validationContext.AllSegments[index + 1];
      if (!(nextSegmentSyntax is ParameterSyntax nextParameterSyntax) || !nextParameterSyntax.IsCatchAll)
      {
        semanticErrors.Add(new InvalidEndOfOptionsSeparatorError(
          separatorSegmentSyntax.Position,
          separatorSegmentSyntax.Length,
          "must be followed by a catch-all parameter"));
      }
    }
  }

  private static void ValidateDuplicateOptionAliases(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    Dictionary<string, OptionSyntax> shortSeen = [];
    Dictionary<string, OptionSyntax> longSeen = [];

    foreach (OptionSyntax optionSyntax in validationContext.Options)
    {
      if (optionSyntax.ShortForm is not null)
      {
        if (shortSeen.TryGetValue(optionSyntax.ShortForm, out OptionSyntax? existingOptionSyntax))
        {
          semanticErrors.Add(new DuplicateOptionAliasError(
            optionSyntax.Position,
            optionSyntax.Length,
            optionSyntax.ShortForm,
            [existingOptionSyntax.LongForm ?? existingOptionSyntax.ShortForm!],
            IsLongForm: false));
        }
        else
        {
          shortSeen[optionSyntax.ShortForm] = optionSyntax;
        }
      }

      if (optionSyntax.LongForm is not null)
      {
        if (longSeen.TryGetValue(optionSyntax.LongForm, out OptionSyntax? existingOptionSyntax))
        {
          semanticErrors.Add(new DuplicateOptionAliasError(
            optionSyntax.Position,
            optionSyntax.Length,
            optionSyntax.LongForm,
            [existingOptionSyntax.LongForm ?? existingOptionSyntax.ShortForm ?? optionSyntax.LongForm],
            IsLongForm: true));
        }
        else
        {
          longSeen[optionSyntax.LongForm] = optionSyntax;
        }
      }
    }
  }

  private static void ValidateMixedCatchAllWithOptional(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    if (validationContext.HasOptionalParameters && validationContext.HasCatchAllParameter)
    {
      ParameterSyntax? catchAllParameterSyntax = validationContext.Parameters.FirstOrDefault(parameterSyntax => parameterSyntax.IsCatchAll) ??
      throw new InvalidOperationException
      ("Internal error: HasCatchAllParameter is true but no catch-all parameter found in context");

      List<string> optionalParams = [.. validationContext.Parameters.Where(parameterSyntax => parameterSyntax.IsOptional && !parameterSyntax.IsCatchAll).Select(parameterSyntax => parameterSyntax.Name)];

      semanticErrors.Add(new MixedCatchAllWithOptionalError(
        catchAllParameterSyntax.Position,
        catchAllParameterSyntax.Length,
        catchAllParameterSyntax.Name,
        optionalParams));
    }
  }

  private static void ValidateRawCatchAllAlone(ValidationContext validationContext, List<SemanticError> semanticErrors)
  {
    foreach (ParameterSyntax parameterSyntax in validationContext.Parameters)
    {
      if (!parameterSyntax.IsRaw)
        continue;

      bool hasOtherParameter = false;
      foreach (ParameterSyntax otherParameterSyntax in validationContext.Parameters)
      {
        if (!ReferenceEquals(otherParameterSyntax, parameterSyntax))
        {
          hasOtherParameter = true;
          break;
        }
      }

      if (hasOtherParameter || validationContext.Options.Count > 0 || validationContext.EndOfOptionsIndex is not null || parameterSyntax.Type is not null)
      {
        semanticErrors.Add(new RawCatchAllNotAloneError(
          parameterSyntax.Position,
          parameterSyntax.Length,
          parameterSyntax.Name));
      }
    }
  }
}
