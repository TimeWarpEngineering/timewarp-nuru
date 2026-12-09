#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that unbound boolean flags act as route discriminators, so overlapping routes coexist without
// NURU_R003.
#endregion

#region Design
// An unbound boolean flag is a required discriminator, so "list --all" and "list {filter?}" reduce differently
// and coexist. A regression of the false NURU_R003 would fail the app build, because R003 is an error.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class UnboundFlagDiscriminatorTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnboundFlagDiscriminatorTests>();

  public static async Task Should_not_warn_nuru_r003_for_unbound_flag_discriminator()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("list --all").WithHandler(() => "all-items").AsQuery().Done()
      .Map("list {filter?}").WithHandler((string? filter) => $"filtered:{filter ?? "none"}").AsQuery().Done()
      .Build();

    int exitCode = await app.RunAsync(["list", "--all"]);
    exitCode.ShouldBe(0);
    terminal.OutputContains("all-items").ShouldBeTrue();

    terminal.ClearOutput();
    exitCode = await app.RunAsync(["list", "foo"]);
    exitCode.ShouldBe(0);
    terminal.OutputContains("filtered:foo").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
