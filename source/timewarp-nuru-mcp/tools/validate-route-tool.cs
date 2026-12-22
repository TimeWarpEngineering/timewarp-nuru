#region Purpose
// MCP tool that validates fluent-API route pattern syntax used with Map() calls.
#endregion

namespace TimeWarp.Nuru.Mcp.Tools;

internal sealed class ValidateRouteTool
{
  [McpServerTool]
  [Description("Validate a TimeWarp.Nuru route pattern and get detailed information")]
  public static string ValidateRoute(
      [Description("The route pattern to validate (e.g., 'deploy {env} --dry-run')")] string pattern)
  {
    try
    {
      CompiledRoute compiledRoute = PatternParser.Parse(pattern);

      List<string> details = [];

      details.Add($"✅ Valid **fluent API** pattern: '{pattern}'");
      details.Add("");
      details.Add("*This validates syntax for `Map(\"pattern\")` calls in the fluent API.*");
      details.Add("");

      if (compiledRoute.PositionalMatchers.Count > 0)
      {
        details.Add("**Positional Matchers:**");
        int position = 0;
        foreach (RouteMatcher routeMatcher in compiledRoute.PositionalMatchers)
        {
          details.Add($"  [{position}] {routeMatcher.ToDisplayString()}");
          position++;
        }

        details.Add("");
      }

      if (compiledRoute.HasCatchAll)
      {
        details.Add($"**Catch-all Parameter:** {compiledRoute.CatchAllParameterName}");
        details.Add("");
      }

      if (compiledRoute.OptionMatchers.Count > 0)
      {
        details.Add("**Options:**");
        foreach (OptionMatcher optionMatcher in compiledRoute.OptionMatchers)
        {
          string optionInfo = $"  {optionMatcher.ParameterName ?? "boolean"}";
          details.Add(optionInfo);
        }

        details.Add("");
      }

      List<OptionMatcher> requiredOptions = [.. compiledRoute.OptionMatchers.Where(optionMatcher => !optionMatcher.IsOptional)];
      if (requiredOptions.Count > 0)
      {
        details.Add("**Required Options:**");
        foreach (OptionMatcher reqOptionMatcher in requiredOptions)
        {
          details.Add($"  {reqOptionMatcher.ToDisplayString()}");
        }

        details.Add("");
      }

      details.Add("**Summary:**");
      details.Add($"  Specificity Score: {compiledRoute.Specificity}");
      int minRequiredArgs = compiledRoute.PositionalMatchers.Count(routeMatcher => routeMatcher is not ParameterMatcher { IsOptional: true });
      details.Add($"  Minimum Required Args: {minRequiredArgs}");

      bool hasParameters = compiledRoute.PositionalMatchers.Any(routeMatcher => routeMatcher is ParameterMatcher);
      bool hasOptions = compiledRoute.OptionMatchers.Count > 0;

      if (hasParameters || hasOptions)
      {
        details.Add("");
        details.Add("---");
        details.Add("");
        details.Add("**For `[NuruRoute]` endpoints:** This pattern syntax differs.");
        details.Add("Use `get_endpoint_info` tool for endpoints documentation.");
        details.Add("Key difference: Use literal pattern + `[Parameter]`/`[Option]` property attributes.");
      }

      return string.Join("\n", details);
    }
    catch (PatternException patternException)
    {
      return $"❌ Invalid route pattern: '{pattern}'\n\nError: {patternException.Message}\n\n" +
             "**Common issues:**\n" +
             "- Missing closing brace '}}' for parameters\n" +
             "- Invalid type constraint (use :int, :string, :double, etc.)\n" +
             "- Catch-all parameter '*' must be last\n" +
             "- Optional parameters must come after required ones\n" +
             "- Invalid option format (use --option or -o)";
    }
  }
}
