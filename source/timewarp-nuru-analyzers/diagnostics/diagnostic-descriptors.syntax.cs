#region Purpose
// Descriptors for NURU_P parse diagnostics: syntax errors in route pattern strings.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  public static readonly DiagnosticDescriptor InvalidParameterSyntaxDiagnosticDescriptor = new(
      id: "NURU_P001",
      title: "Invalid parameter syntax",
      messageFormat: "Invalid parameter syntax '{0}' - use curly braces: {{{1}}}",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Parameters must use curly braces {} instead of angle brackets <>.");

  public static readonly DiagnosticDescriptor UnbalancedBracesDiagnosticDescriptor = new(
      id: "NURU_P002",
      title: "Unbalanced braces in route pattern",
      messageFormat: "Unbalanced braces in route pattern: {0}",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Route patterns must have matching opening and closing braces.");

  public static readonly DiagnosticDescriptor InvalidOptionFormatDiagnosticDescriptor = new(
      id: "NURU_P003",
      title: "Invalid option format",
      messageFormat: "Invalid option format '{0}' - options must start with '--' or '-'",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Options must start with double dash (--) for long form or single dash (-) for short form.");

  public static readonly DiagnosticDescriptor InvalidTypeConstraintDiagnosticDescriptor = new(
      id: "NURU_P004",
      title: "Invalid type constraint",
      messageFormat: "Invalid type constraint '{0}' - use a valid identifier",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "A type constraint must start with a letter or underscore and contain only letters, digits or underscores.");

  public static readonly DiagnosticDescriptor InvalidCharacterDiagnosticDescriptor = new(
      id: "NURU_P005",
      title: "Invalid character in route pattern",
      messageFormat: "Invalid character '{0}' in route pattern",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Route patterns must contain only valid characters.");

  public static readonly DiagnosticDescriptor UnexpectedTokenDiagnosticDescriptor = new(
      id: "NURU_P006",
      title: "Unexpected token in route pattern",
      messageFormat: "{0}, but found '{1}'",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "The parser encountered an unexpected token in the route pattern.");

  public static readonly DiagnosticDescriptor NullPatternDiagnosticDescriptor = new(
      id: "NURU_P007",
      title: "Null route pattern",
      messageFormat: "Route pattern cannot be null",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "The route pattern must not be null.");

  public static readonly DiagnosticDescriptor InvalidIdentifierDiagnosticDescriptor = new(
      id: "NURU_P008",
      title: "Invalid identifier in route pattern",
      messageFormat: "Invalid identifier '{0}' - identifiers must start with a letter or underscore and contain only letters, digits, and underscores",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Parameter names must be valid identifiers (e.g., {my_param} rather than {my-param}).");

  public static readonly DiagnosticDescriptor InvalidModifierCombinationDiagnosticDescriptor = new(
      id: "NURU_P009",
      title: "Invalid parameter modifier combination",
      messageFormat: "Parameter '{0}' cannot combine catch-all (*) and optional (?) modifiers",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "A catch-all parameter already accepts zero or more values, so it cannot also be marked optional.");

  public static readonly DiagnosticDescriptor AdjacentParametersDiagnosticDescriptor = new(
      id: "NURU_P010",
      title: "Adjacent parameters in route pattern",
      messageFormat: "Adjacent parameters must be separated by whitespace (e.g., '{0}' rather than '{1}')",
      category: SyntaxCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Each parameter must be its own whitespace-separated segment of the route pattern.");
}
