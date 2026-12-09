#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcp/timewarp-nuru-mcp.csproj

#region Purpose
// Pins the handler code GenerateHandlerTool produces for route patterns.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Mcp
{

[TestTag("MCP")]
public sealed class HandlerGenerationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<HandlerGenerationTests>();

  public static async Task Should_generate_WithHandler_for_simple_literal()
  {
    string pattern = "status";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(\"status\")");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("() =>");
    result.ShouldContain(".AsCommand()");
    result.ShouldContain(".Done()");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_string_parameter()
  {
    string pattern = "greet {name}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(\"greet {name}\")");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("(string name)");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_optional_parameter()
  {
    string pattern = "deploy {env} {tag?}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(\"deploy {env} {tag?}\")");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("(string env, string? tag)");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_typed_parameter()
  {
    string pattern = "wait {seconds:int}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(\"wait {seconds:int}\")");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("(int seconds)");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_boolean_flag()
  {
    string pattern = "build --verbose";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(\"build --verbose\")");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("(bool verbose)");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_option_value()
  {
    string pattern = "test {project} --filter {pattern}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("(string project");
    result.ShouldContain("string pattern)");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_catch_all()
  {
    string pattern = "docker {*args}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(\"docker {*args}\")");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("(string[] args)");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_WithHandler_with_option_aliases()
  {
    string pattern = "backup {source} --output,-o {dest} --compress,-c";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".Map(");
    result.ShouldContain(".WithHandler(");
    result.ShouldContain("source");
    result.ShouldContain("dest");
    result.ShouldContain("compress");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_include_NuruRoute_alternative_example()
  {
    string pattern = "deploy {env}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain("[NuruRoute(");
    result.ShouldContain("DeployEndpoint");
    result.ShouldContain("Env");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_include_AddBehavior_example()
  {
    string pattern = "backup {source}";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".AddBehavior(");
    result.ShouldContain("INuruBehavior");
    result.ShouldContain(".Implements<");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_include_endpoint_classification()
  {
    string pattern = "status";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain(".AsCommand()");
    result.ShouldContain("AsQuery()");
    result.ShouldContain("AsIdempotentCommand()");
    result.ShouldNotContain("// Error");

    await Task.CompletedTask;
  }

  [Input("test {param {nested}")]
  [Input("invalid --")]
  [Input("deploy {env")]
  public static async Task Should_handle_invalid_patterns_gracefully(string pattern)
  {
    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain("// Error");

    await Task.CompletedTask;
  }

  public static async Task Should_generate_V2_fluent_DSL_by_default()
  {
    string pattern = "status";

    string result = GenerateHandlerTool.GenerateHandler(pattern);

    result.ShouldContain("V2 Fluent DSL Pattern with .WithHandler()");
    result.ShouldContain(".WithDescription(");
    result.ShouldContain(".Done()");
    result.ShouldContain("Source-generated at compile time");

    await Task.CompletedTask;
  }
}

}
