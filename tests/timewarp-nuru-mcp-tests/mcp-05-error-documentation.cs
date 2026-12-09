#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcp/timewarp-nuru-mcp.csproj

#region Purpose
// Pins the error handling documentation returned by ErrorHandlingTool, including for an unknown area.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Mcp
{

[TestTag("MCP")]
public class ErrorDocumentationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ErrorDocumentationTests>();

  [Input("overview")]
  [Input("architecture")]
  [Input("philosophy")]
  public static async Task Should_get_error_handling_info(string area)
  {
    string result = await ErrorHandlingTool.GetErrorHandlingInfoAsync(area);

    result.ShouldNotBeNullOrEmpty();
    result.ShouldNotContain("Unknown area");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_unknown_area()
  {
    string result = await ErrorHandlingTool.GetErrorHandlingInfoAsync("invalid-area");

    result.ShouldContain("Unknown area");

    await Task.CompletedTask;
  }

  [Input("parsing")]
  [Input("binding")]
  [Input("conversion")]
  [Input("execution")]
  [Input("matching")]
  [Input("all")]
  public static async Task Should_get_error_scenarios(string scenario)
  {
    string result = await ErrorHandlingTool.GetErrorScenariosAsync(scenario);

    result.ShouldNotBeNullOrEmpty();
    result.ShouldNotContain("Unknown scenario");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_unknown_scenario()
  {
    string result = await ErrorHandlingTool.GetErrorScenariosAsync("invalid-scenario");

    (result.Contains("Unknown scenario") || result.Contains("Available scenarios")).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_get_best_practices()
  {
    string result = await ErrorHandlingTool.GetErrorHandlingBestPracticesAsync();

    result.ShouldNotBeNullOrEmpty();
    result.ShouldNotContain("Error retrieving");
    result.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_cache_documentation()
  {
    string firstCall = await ErrorHandlingTool.GetErrorHandlingInfoAsync("overview");

    string secondCall = await ErrorHandlingTool.GetErrorHandlingInfoAsync("overview");

    firstCall.ShouldBe(secondCall);

    await Task.CompletedTask;
  }

  public static async Task Should_force_refresh_documentation()
  {
    string firstCall = await ErrorHandlingTool.GetErrorHandlingInfoAsync("overview");

    string refreshed = await ErrorHandlingTool.GetErrorHandlingInfoAsync("overview", forceRefresh: true);

    refreshed.ShouldNotBeNullOrEmpty();
    refreshed.Length.ShouldBeGreaterThan(50);

    await Task.CompletedTask;
  }

  public static async Task Should_get_parsing_error_scenarios()
  {
    string result = await ErrorHandlingTool.GetErrorScenariosAsync("parsing");

    result.ShouldContain("pars");
    result.Length.ShouldBeGreaterThan(100);

    await Task.CompletedTask;
  }

  public static async Task Should_get_binding_error_scenarios()
  {
    string result = await ErrorHandlingTool.GetErrorScenariosAsync("binding");

    result.ShouldContain("bind");
    result.Length.ShouldBeGreaterThan(100);

    await Task.CompletedTask;
  }

  public static async Task Should_get_conversion_error_scenarios()
  {
    string result = await ErrorHandlingTool.GetErrorScenariosAsync("conversion");

    result.ShouldContain("conver");
    result.Length.ShouldBeGreaterThan(100);

    await Task.CompletedTask;
  }

  public static async Task Should_get_all_error_scenarios()
  {
    string result = await ErrorHandlingTool.GetErrorScenariosAsync("all");

    result.ShouldNotBeNullOrEmpty();
    result.Length.ShouldBeGreaterThan(200);

    await Task.CompletedTask;
  }
}

}
