#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test that generated code fully qualifies the Unit type so async Unit handlers compile.
#endregion

#region Design
// The test asserts only that the generated code compiled and ran without ambiguity errors.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.UnitTypeAmbiguity
{
  [TestTag("Generator")]
  [TestTag("Regression")]
  public class UnitTypeAmbiguityTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<UnitTypeAmbiguityTests>();

    public static async Task Should_support_async_expression_body_delegate_returning_unit()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("ping").WithHandler(async () => { await Task.Delay(1); return Unit.Value; })
        .WithDescription("Async handler returning Unit").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["ping"]);

      exitCode.ShouldBe(0);
    }

    public static async Task Should_support_async_block_body_delegate_with_param_returning_unit()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("echo {message}").WithHandler(async (string message) =>
        {
          await Task.Delay(1);
          return Unit.Value;
        }).WithDescription("Async handler with param returning Unit").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["echo", "hello"]);

      exitCode.ShouldBe(0);
    }
  }
}
