#region Purpose
// Source-generated System.Text.Json context for Nuru's own types, so serialization is AOT and trimming
// safe.
#endregion

#region Design
// AOT and trimming constraint: Nuru's own types must serialize without reflection. Exceptions
// are the hazard, because default exception metadata reaches TargetSite. The context registers
// them for type info but always routes them through SafeExceptionConverter, and the IL2026
// suppression is justified only by that guarantee. The generated JSON output path falls back to
// this context for built-in types after the user-types context; user types belong in the
// app's own JsonSerializerContext.
#endregion

namespace TimeWarp.Nuru;

[UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
    Justification = "Exception types use SafeExceptionConverter which handles serialization without accessing TargetSite. " +
                    "The generated metadata that accesses TargetSite is protected by TryGetTypeInfoForRuntimeCustomConverter check and is never executed.")]
[JsonSerializable(typeof(Exception))]
[JsonSerializable(typeof(InvalidOperationException))]
[JsonSerializable(typeof(ArgumentException))]
[JsonSerializable(typeof(ParseException))]
[JsonSerializable(typeof(PatternException))]
[JsonSerializable(typeof(SemanticError))]
[JsonSerializable(typeof(DuplicateParameterNamesError))]
[JsonSerializable(typeof(ConflictingOptionalParametersError))]
[JsonSerializable(typeof(CatchAllNotAtEndError))]
[JsonSerializable(typeof(MixedCatchAllWithOptionalError))]
[JsonSerializable(typeof(DuplicateOptionAliasError))]
[JsonSerializable(typeof(OptionalBeforeRequiredError))]
[JsonSerializable(typeof(InvalidEndOfOptionsSeparatorError))]
[JsonSerializable(typeof(OptionsAfterEndOfOptionsSeparatorError))]
[JsonSerializable(typeof(RawCatchAllNotAloneError))]
[JsonSerializable(typeof(ParseError))]
[JsonSerializable(typeof(InvalidParameterSyntaxError))]
[JsonSerializable(typeof(UnbalancedBracesError))]
[JsonSerializable(typeof(InvalidOptionFormatError))]
[JsonSerializable(typeof(InvalidTypeConstraintError))]
[JsonSerializable(typeof(InvalidCharacterError))]
[JsonSerializable(typeof(UnexpectedTokenError))]
[JsonSerializable(typeof(NullPatternError))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(long?))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(double?))]
[JsonSerializable(typeof(float))]
[JsonSerializable(typeof(float?))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(decimal?))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(bool?))]
[JsonSerializable(typeof(DateTime))]
[JsonSerializable(typeof(DateTime?))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(DateTimeOffset?))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(Guid?))]
[JsonSerializable(typeof(TimeSpan))]
[JsonSerializable(typeof(TimeSpan?))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(List<int>))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(Dictionary<string, int>))]
[JsonSerializable(typeof(List<SemanticError>))]
[JsonSerializable(typeof(List<ParseError>))]
[JsonSerializable(typeof(IReadOnlyList<SemanticError>))]
[JsonSerializable(typeof(IReadOnlyList<ParseError>))]
[JsonSerializable(typeof(object))]
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters = [typeof(SafeExceptionConverter)])]
public partial class NuruJsonSerializerContext : JsonSerializerContext;
