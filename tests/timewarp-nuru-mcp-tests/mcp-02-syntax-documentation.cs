#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcp/timewarp-nuru-mcp.csproj

#region Purpose
// Pins the route syntax documentation returned by GetSyntaxTool.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Mcp
{

[TestTag("MCP")]
public class SyntaxDocumentationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SyntaxDocumentationTests>();

  [Input("literals")]
  [Input("parameters")]
  [Input("types")]
  [Input("optional")]
  [Input("catchall")]
  [Input("options")]
  [Input("descriptions")]
  public static async Task Should_get_specific_syntax_element(string element)
  {
    string result = GetSyntaxTool.GetSyntax(element);

    result.ShouldNotBeNullOrEmpty();
    result.ShouldNotContain("Unknown syntax element");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_get_all_syntax()
  {
    string result = GetSyntaxTool.GetSyntax("all");

    result.ShouldContain("Route Pattern Syntax Reference");
    result.Length.ShouldBeGreaterThan(500);

    await Task.CompletedTask;
  }

  [Input("param")]
  [Input("opt")]
  [Input("catch")]
  public static async Task Should_support_partial_matching(string partial)
  {
    string result = GetSyntaxTool.GetSyntax(partial);

    result.ShouldNotContain("Unknown syntax element");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_unknown_syntax_element()
  {
    string result = GetSyntaxTool.GetSyntax("foobar");

    result.ShouldContain("Unknown syntax element");
    result.ShouldContain("Available elements");

    await Task.CompletedTask;
  }

  [Input("basic")]
  [Input("typed")]
  [Input("optional")]
  [Input("catchall")]
  [Input("options")]
  [Input("complex")]
  public static async Task Should_get_pattern_examples(string feature)
  {
    string result = GetSyntaxTool.GetPatternExamples(feature);

    result.ShouldNotBeNullOrEmpty();
    result.ShouldNotContain("Unknown feature");
    result.ShouldContain("```csharp");
    result.Length.ShouldBeGreaterThan(100);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_unknown_pattern_feature()
  {
    string result = GetSyntaxTool.GetPatternExamples("nonexistent");

    result.ShouldContain("Unknown feature");

    await Task.CompletedTask;
  }

  public static async Task Should_return_literals_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("literals");

    result.ShouldContain("status");
    result.ShouldContain("git commit");

    await Task.CompletedTask;
  }

  public static async Task Should_return_parameters_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("parameters");

    result.ShouldContain("{name}");

    await Task.CompletedTask;
  }

  public static async Task Should_return_types_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("types");

    result.ShouldContain(":int");
    result.ShouldContain(":double");
    result.ShouldContain(":bool");

    await Task.CompletedTask;
  }

  public static async Task Should_return_optional_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("optional");

    result.ShouldContain("?");
    result.ShouldContain("nullable");

    await Task.CompletedTask;
  }

  public static async Task Should_return_catchall_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("catchall");

    result.ShouldContain("{*args}");
    result.ShouldContain("array");

    await Task.CompletedTask;
  }

  public static async Task Should_return_options_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("options");

    result.ShouldContain("--");
    result.ShouldContain("-");

    await Task.CompletedTask;
  }

  public static async Task Should_return_descriptions_syntax_details()
  {
    string result = GetSyntaxTool.GetSyntax("descriptions");

    result.ShouldContain("|");
    result.ShouldContain("Description");

    await Task.CompletedTask;
  }
}

}
