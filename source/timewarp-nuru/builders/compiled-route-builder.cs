#region Purpose
// Standalone fluent builder that produces CompiledRoute instances without parsing a pattern string.
#endregion

#region Design
// Runtime-only route construction: NuruGenerator dispatches calls by containing type name
// (NuruAppBuilder, EndpointBuilder, GroupBuilder, GroupEndpointBuilder, NestedCompiledRouteBuilder,
// NuruApp) and this type is not among them, so nothing here is interpreted at compile time.
// Specificity is accumulated as segments are added, using weights that must equal the pattern
// compiler's (documentation/developer/design/resolver/specificity-algorithm.md), so a built route
// and the same route parsed from a string order identically.
// Boolean flags derive their parameter name from the long form (camel case), and flags or repeated
// options are always optional at runtime, mirroring the pattern compiler.
// - WithOption(): isOptionalFlag affects specificity scoring only; boolean flags and repeated
//   options are always optional at runtime. The derived flag parameter name strips dashes and
//   underscores and lowercases the first character ("dry-run" becomes "dryrun"), which differs from
//   the source generator's per-word camelCasing ("dryRun"); each path is consistent for its own
//   parameter binding.
// - WithCatchAll(): only one catch-all per route (throws otherwise); it should be the last segment.
// - WithMessageType(): tells AI agents how to treat the route. Query is safe to run and retry,
//   Command needs confirmation and no auto-retry, IdempotentCommand is safe to retry on failure.
#endregion

namespace TimeWarp.Nuru;

public sealed class CompiledRouteBuilder : IBuilder<CompiledRoute>
{
  private readonly List<RouteMatcher> Segments = [];
  private string? CatchAllParameterName;
  private int Specificity;
  private MessageType MessageType = MessageType.Command;

  private const int SpecificityLiteralSegment = 100;
  private const int SpecificityRequiredOption = 50;
  private const int SpecificityOptionalOption = 25;
  private const int SpecificityTypedParameter = 20;
  private const int SpecificityUntypedParameter = 10;
  private const int SpecificityOptionalParameter = 5;
  private const int SpecificityCatchAll = 1;

  public CompiledRouteBuilder WithLiteral(string value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value);
    Segments.Add(new LiteralMatcher(value));
    Specificity += SpecificityLiteralSegment;
    return this;
  }

  public CompiledRouteBuilder WithParameter(
    string name,
    string? type = null,
    string? description = null,
    bool isOptional = false)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    Segments.Add(new ParameterMatcher(name, isCatchAll: false, type, description, isOptional));

    if (isOptional)
    {
      Specificity += SpecificityOptionalParameter;
    }
    else
    {
      Specificity += string.IsNullOrEmpty(type) ? SpecificityUntypedParameter : SpecificityTypedParameter;
    }

    return this;
  }

  public CompiledRouteBuilder WithOption(
    string longForm,
    string? shortForm = null,
    string? parameterName = null,
    bool expectsValue = false,
    string? parameterType = null,
    bool parameterIsOptional = false,
    string? description = null,
    bool isOptionalFlag = false,
    bool isRepeated = false)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(longForm);

    string matchPattern = $"--{longForm}";
    string? alternateForm = shortForm is not null ? $"-{shortForm}" : null;

    string? resolvedParamName = parameterName;
    if (resolvedParamName is null && !expectsValue)
    {
      resolvedParamName = ToCamelCase(longForm);
    }

    bool isOptionalAtRuntime = isOptionalFlag || !expectsValue || isRepeated;

    Segments.Add(new OptionMatcher(
      matchPattern: matchPattern,
      expectsValue: expectsValue,
      parameterName: resolvedParamName,
      alternateForm: alternateForm,
      description: description,
      isOptional: isOptionalAtRuntime,
      isRepeated: isRepeated,
      parameterIsOptional: parameterIsOptional
    ));

    Specificity += isOptionalFlag ? SpecificityOptionalOption : SpecificityRequiredOption;

    if (expectsValue)
    {
      if (parameterIsOptional)
      {
        Specificity += SpecificityOptionalParameter;
      }
      else if (!string.IsNullOrEmpty(parameterType))
      {
        Specificity += SpecificityTypedParameter;
      }
      else
      {
        Specificity += SpecificityUntypedParameter;
      }
    }

    return this;
  }

  public CompiledRouteBuilder WithCatchAll(
    string name,
    string? type = null,
    string? description = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);

    if (CatchAllParameterName is not null)
    {
      throw new InvalidOperationException("Only one catch-all parameter is allowed per route.");
    }

    CatchAllParameterName = name;
    Segments.Add(new ParameterMatcher(name, isCatchAll: true, type, description, isOptional: false));
    Specificity += SpecificityCatchAll;
    return this;
  }

  public CompiledRouteBuilder WithMessageType(MessageType messageType)
  {
    MessageType = messageType;
    return this;
  }

  public CompiledRoute Build()
  {
    return new CompiledRoute
    {
      Segments = Segments.ToArray(),
      CatchAllParameterName = CatchAllParameterName,
      Specificity = Specificity,
      MessageType = MessageType
    };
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
