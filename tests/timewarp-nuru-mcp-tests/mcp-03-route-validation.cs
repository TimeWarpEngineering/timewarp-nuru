#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcp/timewarp-nuru-mcp.csproj

#region Purpose
// Pins route pattern validation by ValidateRouteTool.
#endregion

#region Design
// A failed validation must say so in its output; optional parameters are shown with the ? symbol.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Mcp
{

[TestTag("MCP")]
public class RouteValidationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RouteValidationTests>();

  [Input("status")]
  [Input("git commit")]
  [Input("deploy {env}")]
  [Input("deploy {env} {tag?}")]
  [Input("delay {ms:int}")]
  [Input("docker {*args}")]
  [Input("build --verbose")]
  [Input("build --config {mode}")]
  public static async Task Should_validate_correct_route_patterns(string pattern)
  {
    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain(pattern);
    result.ShouldNotContain("Error");
    result.ShouldNotContain("Invalid");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_validate_complex_pattern_with_descriptions()
  {
    string pattern = "deploy {env|Environment} --dry-run,-d|Preview";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain(pattern);
    result.ShouldNotContain("Error");

    await Task.CompletedTask;
  }

  [Input("deploy {env")]
  [Input("prompt <input>")]
  public static async Task Should_detect_invalid_route_patterns(string pattern)
  {
    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain(pattern);
    (result.Contains("Error") || result.Contains("Invalid") || result.Contains("NURU_")).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_provide_detailed_feedback_for_valid_pattern()
  {
    string pattern = "deploy {env} --tag {t}";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("deploy");
    result.ShouldContain("{env}");
    result.ShouldContain("--tag");
    result.ShouldContain("{t}");

    await Task.CompletedTask;
  }

  public static async Task Should_show_parameter_types()
  {
    string pattern = "wait {seconds:int} {message?}";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("int");
    result.ShouldContain("?");

    await Task.CompletedTask;
  }

  public static async Task Should_show_catch_all_parameter()
  {
    string pattern = "run {*args}";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("args");
    result.ShouldContain("*");

    await Task.CompletedTask;
  }

  public static async Task Should_show_option_flags()
  {
    string pattern = "build --verbose --watch";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("--verbose");
    result.ShouldContain("--watch");

    await Task.CompletedTask;
  }

  public static async Task Should_show_option_with_value()
  {
    string pattern = "server --port {num:int}";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("--port");
    result.ShouldContain("num");
    result.ShouldContain("int");

    await Task.CompletedTask;
  }

  public static async Task Should_show_option_aliases()
  {
    string pattern = "build --verbose,-v";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("--verbose");
    result.ShouldContain("-v");

    await Task.CompletedTask;
  }

  public static async Task Should_detect_unclosed_brace()
  {
    string pattern = "deploy {env";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("deploy {env");
    (result.Contains("Error") || result.Contains("unclosed") || result.Contains("NURU_")).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_detect_invalid_angle_brackets()
  {
    string pattern = "prompt <input>";

    string result = ValidateRouteTool.ValidateRoute(pattern);

    result.ShouldContain("prompt <input>");
    (result.Contains("Error") || result.Contains("Invalid") || result.Contains("NURU_")).ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
