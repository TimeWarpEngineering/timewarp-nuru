#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-mcp/timewarp-nuru-mcp.csproj

#region Purpose
// Pins GetExampleTool example retrieval against the examples manifest it fetches from GitHub.
#endregion

#region Design
// GetExampleTool fetches the manifest and example files from GitHub master (samples/examples.json). Assertions use
// example IDs and paths from that manifest, so update them when samples/examples.json changes.
// Many *-endpoint manifest entries point at paths that no longer exist (manifest drift); hello-world-endpoint is one
// that resolves, and logging-serilog-endpoint's path is dead.
// Two calls that both succeed return identical content; a second call uses the cache.
#endregion

#region Open Questions
// The manifest still lists dead example paths; assertions avoid them until the manifest is fixed.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Mcp
{

[TestTag("MCP")]
public class ExampleRetrievalTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ExampleRetrievalTests>();

  public static async Task Should_list_all_available_examples()
  {
    string result = await GetExampleTool.ListExamplesAsync();

    result.ShouldContain("hello-world-fluent");
    result.ShouldContain("hello-world-endpoint");
    result.ShouldContain("calculator-fluent");
    result.ShouldContain("calculator-endpoint");
    result.ShouldContain("pipeline-basic-fluent");
    result.ShouldContain("logging-fluent");
    result.ShouldContain("logging-serilog-endpoint");

    await Task.CompletedTask;
  }

  public static async Task Should_retrieve_hello_world_example()
  {
    string result = await GetExampleTool.GetExampleAsync("hello-world-fluent");

    result.Length.ShouldBeGreaterThan(100);
    result.ShouldContain("fluent-hello-world-lambda.cs");
    result.ShouldContain("Fluent DSL");

    await Task.CompletedTask;
  }

  public static async Task Should_retrieve_calculator_fluent_example()
  {
    string result = await GetExampleTool.GetExampleAsync("calculator-fluent");

    result.Length.ShouldBeGreaterThan(500);
    result.ShouldContain("fluent-calculator-delegate.cs");
    result.ShouldContain("Fluent DSL");

    await Task.CompletedTask;
  }

  public static async Task Should_retrieve_hello_world_endpoint_example()
  {
    string result = await GetExampleTool.GetExampleAsync("hello-world-endpoint");

    result.Length.ShouldBeGreaterThan(100);
    result.ShouldContain("endpoint-hello-world.cs");
    result.ShouldContain("Endpoint DSL");

    await Task.CompletedTask;
  }

  public static async Task Should_retrieve_unified_pipeline_example()
  {
    string result = await GetExampleTool.GetExampleAsync("unified-pipeline");

    result.Length.ShouldBeGreaterThan(500);
    result.ShouldContain("hybrid-unified-pipeline.cs");

    await Task.CompletedTask;
  }

  public static async Task Should_retrieve_console_logging_example()
  {
    string result = await GetExampleTool.GetExampleAsync("logging-fluent");

    result.Length.ShouldBeGreaterThan(100);
    result.ShouldContain("fluent-logging-console.cs");

    await Task.CompletedTask;
  }

  public static async Task Should_retrieve_testing_output_example()
  {
    string result = await GetExampleTool.GetExampleAsync("testing-output-fluent");

    result.Length.ShouldBeGreaterThan(100);
    result.ShouldContain("fluent-testing-output-capture.cs");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_unknown_example()
  {
    string result = await GetExampleTool.GetExampleAsync("nonexistent");

    result.ShouldContain("not found");
    result.ShouldContain("Available examples");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_force_refresh()
  {
    string firstResult = await GetExampleTool.GetExampleAsync("hello-world-fluent");

    string refreshedResult = await GetExampleTool.GetExampleAsync("hello-world-fluent", forceRefresh: true);

    refreshedResult.Length.ShouldBeGreaterThan(100);
    refreshedResult.ShouldContain("fluent-hello-world-lambda.cs");

    await Task.CompletedTask;
  }

  public static async Task Should_use_memory_cache_on_second_call()
  {
    string firstResult = await GetExampleTool.GetExampleAsync("hello-world-fluent");

    string secondResult = await GetExampleTool.GetExampleAsync("hello-world-fluent");

    firstResult.ShouldBe(secondResult);

    await Task.CompletedTask;
  }

  public static async Task Should_check_cache_status()
  {
    await GetExampleTool.GetExampleAsync("hello-world-fluent");

    string cacheStatus = CacheManagementTool.CacheStatus();

    cacheStatus.ShouldContain("cache");
    cacheStatus.Length.ShouldBeGreaterThan(10);

    await Task.CompletedTask;
  }

  public static async Task Should_support_list_command_alias()
  {
    string result = await GetExampleTool.GetExampleAsync("list");

    result.ShouldContain("Available examples");
    result.ShouldContain("hello-world-fluent");
    result.ShouldContain("calculator-fluent");

    await Task.CompletedTask;
  }
}

}
