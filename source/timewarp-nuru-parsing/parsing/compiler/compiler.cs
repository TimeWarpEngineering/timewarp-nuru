#region Purpose
// Compiles the route pattern syntax tree into the runtime CompiledRoute structure.
#endregion

#region Design
// Specificity scoring: higher scores mark more specific routes that are tried first; the constants
// are documented in documentation/developer/design/resolver/specificity-algorithm.md. Only an
// explicitly optional flag, marked with a question mark, scores lower. Boolean flags and repeated
// options are optional at runtime but still score as required for specificity.
// Options: the long form is the primary pattern and the short form is the alternate; when only a short
// form exists it is the primary. An option without a parameter is a boolean flag: its parameter name is
// the option name converted to camelCase. An option expects a value only when it has a parameter.
// End-of-options produces no matcher. It is a structural marker: everything after it is positional,
// and the catch-all that follows does the actual matching.
// The compiler holds visit state and is reset at the start of each Compile call.
#endregion

namespace TimeWarp.Nuru;

internal sealed class Compiler : SyntaxVisitor<object?>
{
  private const int SpecificityLiteralSegment = 100;
  private const int SpecificityRequiredOption = 50;
  private const int SpecificityOptionalOption = 25;
  private const int SpecificityTypedParameter = 20;
  private const int SpecificityUntypedParameter = 10;
  private const int SpecificityOptionalParameter = 5;
  private const int SpecificityCatchAll = 1;

#if !ANALYZER_BUILD
  private readonly ILogger<Compiler> Logger;
#endif
  private readonly List<RouteMatcher> Segments = [];
  private string? CatchAllParameterName;
  private int Specificity;

#if !ANALYZER_BUILD
  public Compiler() : this(null) { }

  public Compiler(ILogger<Compiler>? logger = null)
  {
    Logger = logger ?? NullLogger<Compiler>.Instance;
  }
#else
  public Compiler() { }
#endif

  public CompiledRoute Compile(Syntax syntax)
  {
    Segments.Clear();
    CatchAllParameterName = null;
    Specificity = 0;

    VisitPattern(syntax);

    return new CompiledRoute
    {
      Segments = Segments.ToArray(),
      CatchAllParameterName = CatchAllParameterName,
      Specificity = Specificity
    };
  }

  public override object? VisitLiteral(LiteralSyntax literal)
  {
    Segments.Add(new LiteralMatcher(literal.Value));
    Specificity += SpecificityLiteralSegment;
    return null;
  }

  public override object? VisitParameter(ParameterSyntax parameter)
  {
    if (parameter.IsCatchAll)
    {
      CatchAllParameterName = parameter.Name;
      Specificity += SpecificityCatchAll;
    }
    else if (parameter.IsOptional)
    {
      Specificity += SpecificityOptionalParameter;
    }
    else if (!string.IsNullOrEmpty(parameter.Type))
    {
      Specificity += SpecificityTypedParameter;
    }
    else
    {
      Specificity += SpecificityUntypedParameter;
    }

    ParameterMatcher parameterMatcher = new(
        parameter.Name,
        parameter.IsCatchAll,
        parameter.Type,
        parameter.Description,
        parameter.IsOptional,
        parameter.IsRaw);

    Segments.Add(parameterMatcher);
    return null;
  }

  public override object? VisitOption(OptionSyntax option)
  {
    string? optionShortSyntax =
      option.ShortForm is not null
      ? $"-{option.ShortForm}"
      : null;

    string? optionLongSyntax =
      option.LongForm is not null
      ? $"--{option.LongForm}"
      : null;

    string optionSyntax =
      optionLongSyntax
      ?? optionShortSyntax
      ?? throw new ParseException("Option must have a syntax");

    string? alternateForm =
      (optionLongSyntax is not null && optionShortSyntax is not null)
      ? optionShortSyntax
      : null;

    bool expectsValue = option.ParameterSyntax is not null;
    string? valueParameterName = option.ParameterSyntax?.Name;

    if (valueParameterName is null && !expectsValue)
    {
      valueParameterName = ToCamelCase(option.LongForm ?? option.ShortForm ?? "");
#if !ANALYZER_BUILD
      ParsingLoggerMessages.SettingBooleanOptionParameter(Logger, valueParameterName!, null);
#endif
    }

    bool isRepeated = option.ParameterSyntax?.IsRepeated ?? false;
    bool isOptional = option.IsOptional || !expectsValue || isRepeated;

    bool isOptionalForSpecificity = option.IsOptional;
    Specificity += isOptionalForSpecificity ? SpecificityOptionalOption : SpecificityRequiredOption;

    if (option.ParameterSyntax is not null)
    {
      if (option.ParameterSyntax.IsCatchAll)
      {
        CatchAllParameterName = option.ParameterSyntax.Name;
        Specificity += SpecificityCatchAll;
      }
      else if (option.ParameterSyntax.IsOptional)
      {
        Specificity += SpecificityOptionalParameter;
      }
      else if (!string.IsNullOrEmpty(option.ParameterSyntax.Type))
      {
        Specificity += SpecificityTypedParameter;
      }
      else
      {
        Specificity += SpecificityUntypedParameter;
      }
    }

    OptionMatcher optionMatcher =
      new(
        matchPattern: optionSyntax,
        expectsValue: expectsValue,
        parameterName: valueParameterName,
        alternateForm: alternateForm,
        description: option.Description ?? option.ParameterSyntax?.Description,
        isOptional: isOptional,
        isRepeated: isRepeated,
        parameterIsOptional: option.ParameterSyntax?.IsOptional ?? false
      );

    Segments.Add(optionMatcher);
    return null;
  }

  public override object? VisitEndOfOptions(EndOfOptionsSyntax endOfOptions)
  {
    return null;
  }

  private static string ToCamelCase(string input)
  {
    if (string.IsNullOrEmpty(input))
      return input;

    string cleaned = input.Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
    if (cleaned.Length == 0)
      return input;

    return char.ToLowerInvariant(cleaned[0]) + cleaned[1..];
  }
}
