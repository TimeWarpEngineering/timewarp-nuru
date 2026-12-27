#region Purpose
// Constants for the built-in CLI flags (--help, -h, --version, --capabilities) shared by emitters.
#endregion

#region Design
// PatternMatchExpression reserves single-argument built-ins for the generated dispatcher.
// The opt-in mcp and serve routes are matched separately.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class BuiltInFlags
{
  public static readonly string[] HelpForms = ["--help", "-h"];

  public static readonly string[] VersionForms = ["--version"];

  public static readonly string[] CapabilitiesForms = ["--capabilities"];

  public const string McpRouteForm = "mcp";

  public const string ServeRouteForm = "serve";

  public static readonly string PatternMatchExpression =
    "[" + string.Join(" or ", HelpForms.Concat(VersionForms).Concat(CapabilitiesForms).Select(form => $"\"{form}\"")) + "]";
}
