#region Purpose
// Constants for the built-in CLI flags (--help, -h, --version, --capabilities) shared by emitters.
#endregion

#region Design
// - `JsonArgsForm` is peeled before route matching, so empty-pattern routes never see it; it is not in `All`
//   or `PatternMatchExpression`.
// - `McpRouteForm` and `ServeRouteForm` are opt-in routes (`AddMcpRoute()`, `AddServeRoute()`) and are not in `All`.
// - `PatternMatchExpression` is spliced into generated code as `routeArgs is [...]`;
//   `IsBuiltInFlagRoutePattern` is used by generator analysis against `route.OriginalPattern`. Both must stay
//   in sync with `All`.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class BuiltInFlags
{
  public static readonly string[] HelpForms = ["--help", "-h"];

  public static readonly string[] VersionForms = ["--version"];

  public static readonly string[] CapabilitiesForms = ["--capabilities"];

  public const string JsonArgsForm = "--json-args";

  public const string McpRouteForm = "mcp";

  public const string ServeRouteForm = "serve";

  public static readonly string[] SearchForms = ["--search", "-s"];

  public static readonly string[] All = ["--help", "-h", "--version", "--capabilities", "--search", "-s"];

  public const string PatternMatchExpression = "[\"--help\" or \"-h\"] or [\"--version\"] or [\"--capabilities\"] or [\"--search\"] or [\"-s\"]";

  public const string IsBuiltInFlagRoutePattern = "\"--help\" or \"-h\" or \"--version\" or \"--capabilities\" or \"--search\" or \"-s\"";
}
