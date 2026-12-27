#region Purpose
// Report configuration that cannot be represented in the generated app.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  public static readonly DiagnosticDescriptor UnreadableBuilderArgumentDiagnosticDescriptor = new(
    id: "NURU_D001",
    title: "Unreadable builder argument",
    messageFormat: "{0}",
    category: "Nuru.Builder",
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true);
}
