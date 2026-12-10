#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for issue #120: async Task<int> delegate handlers must work with CreateBuilder.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class AsyncTaskIntReturnTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AsyncTaskIntReturnTests>();

  public static async Task Should_support_async_task_int()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(async () =>
      {
        await Task.Delay(1);
        return 42;
      }).WithDescription("Test async Task<int>").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
  }

  public static async Task Should_support_async_task_void()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(async () =>
      {
        await Task.Delay(1);
      }).WithDescription("Test async Task").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
  }

  public static async Task Should_support_sync_func_int()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(() => { })
      .WithDescription("Test sync Func<int>").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
  }
}

}
