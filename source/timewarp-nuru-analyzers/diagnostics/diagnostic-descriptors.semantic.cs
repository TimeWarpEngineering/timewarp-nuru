#region Purpose
// Descriptors for NURU_S semantic diagnostics: validation issues in an otherwise parseable route pattern.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  public static readonly DiagnosticDescriptor DuplicateParameterNamesDiagnosticDescriptor = new(
      id: "NURU_S001",
      title: "Duplicate parameter names in route",
      messageFormat: "Duplicate parameter name '{0}' found in route pattern",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Each parameter name must be unique within a route pattern.");

  public static readonly DiagnosticDescriptor ConflictingOptionalParametersDiagnosticDescriptor = new(
      id: "NURU_S002",
      title: "Conflicting optional parameters",
      messageFormat: "Multiple consecutive optional parameters create ambiguity: {0}",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Having multiple consecutive optional parameters creates parsing ambiguity.");

  public static readonly DiagnosticDescriptor CatchAllNotAtEndDiagnosticDescriptor = new(
      id: "NURU_S003",
      title: "Catch-all parameter not at end of route",
      messageFormat: "Catch-all parameter '{0}' must be the last segment in the route (found '{1}' after it)",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Catch-all parameters (*) must appear as the last segment in a route pattern.");

  public static readonly DiagnosticDescriptor MixedCatchAllWithOptionalDiagnosticDescriptor = new(
      id: "NURU_S004",
      title: "Mixed catch-all with optional parameters",
      messageFormat: "Cannot mix optional parameters [{0}] with catch-all parameter '{1}' in the same route",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Routes cannot contain both optional parameters and catch-all parameters.");

  public static readonly DiagnosticDescriptor DuplicateOptionAliasDiagnosticDescriptor = new(
      id: "NURU_S005",
      title: "Option with duplicate alias",
      messageFormat: "Option has duplicate alias '{0}' (conflicts with: {1})",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Options cannot have the same alias specified multiple times.");

  public static readonly DiagnosticDescriptor OptionalBeforeRequiredDiagnosticDescriptor = new(
      id: "NURU_S006",
      title: "Optional parameter before required parameter",
      messageFormat: "Optional parameter '{0}' appears before required parameter '{1}'",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Optional parameters must appear after all required parameters.");

  public static readonly DiagnosticDescriptor InvalidEndOfOptionsSeparatorDiagnosticDescriptor = new(
      id: "NURU_S007",
      title: "Invalid end-of-options separator",
      messageFormat: "Invalid use of end-of-options separator: {0}",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "The end-of-options separator '--' must be used correctly.");

  public static readonly DiagnosticDescriptor OptionsAfterEndOfOptionsSeparatorDiagnosticDescriptor = new(
      id: "NURU_S008",
      title: "Options after end-of-options separator",
      messageFormat: "Option '{0}' appears after end-of-options separator '--'",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Options cannot appear after the end-of-options separator.");

  public static readonly DiagnosticDescriptor UnresolvedTypeConverterTypeDiagnosticDescriptor = new(
      id: "NURU_S009",
      title: "Unresolved type converter type",
      messageFormat: "Could not resolve the type of the type converter passed to AddTypeConverter(); the converter was not registered",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "AddTypeConverter() requires the converter's type to be resolvable via the semantic model so its fully qualified name can be emitted into generated code.");

  public static readonly DiagnosticDescriptor UnknownTypeConstraintDiagnosticDescriptor = new(
      id: "NURU_S010",
      title: "Unknown type constraint",
      messageFormat: "{0} uses type constraint '{1}' in route '{2}', which {3}",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "The generator converts a typed route value with a built-in parser, EnumTypeConverter<T> for an enum handler parameter, " +
                   "or a custom converter registered with AddTypeConverter(). A constraint that names none of them has no conversion. " +
                   "Register a converter, use its target type name or its ConstraintAlias, or fix the constraint. " +
                   "ConstraintAlias is read from the converter source and must be a constant string. " +
                   "A typed catch-all converts built-in element types only; a repeated option converts built-in and enum elements.");

  public static readonly DiagnosticDescriptor RawCatchAllNotAloneDiagnosticDescriptor = new(
      id: "NURU_S011",
      title: "Raw catch-all is not alone",
      messageFormat: "Raw catch-all '{0}' must be the route's only parameter, with no options and no type constraint",
      category: SemanticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "A raw catch-all ({**name} or [Parameter(IsCatchAll = true, IsRaw = true)]) takes every remaining token unchanged. The route may have leading literals only. Other parameters, options, '--', and a type constraint are a build error.");
}
