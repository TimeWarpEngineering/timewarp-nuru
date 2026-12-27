#!/usr/bin/env -S dotnet --

#region Purpose
// Pins how the generated invoker writes a handler result that is a user value type: an enum prints its
// member name, a user struct is written with no null guard, and a Nullable<TEnum> null writes nothing.
#endregion

#region Design
// Regression: the invoker decided "value type" from the type name, so only BCL value types skipped the `result
// is not null` guard and the `result?.ToString()` JSON fallback. A user enum or struct result got both and
// failed with CS0037 / CS0023. Each test only compiles when the generator reads the result type from the
// semantic model.
// The result types live in the global namespace: the invoker declares a delegate result local by its short
// type name, so a type in a namespace the generated file does not import fails with CS0246 (a separate
// defect).
// Output is JSON from a generated context or the ToString() fallback; either names both members.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.ValueTypeResults
{

[TestTag("Routing")]
public class ValueTypeResultTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ValueTypeResultTests>();

  public static async Task Should_print_enum_result_member_name()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("vtr-mode {vtrShade:VtrShade}").WithHandler((VtrShade vtrShade) => vtrShade).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["vtr-mode", "Dark"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("Dark");
  }

  public static async Task Should_print_async_enum_result_member_name()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("vtr-async")
        .WithHandler(async () =>
        {
          await Task.Yield();
          return VtrShade.Light;
        })
        .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["vtr-async"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("Light");
  }

  public static async Task Should_print_enum_result_from_method_group()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("vtr-pick").WithHandler(VtrHandlers.Pick).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["vtr-pick"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("Dark");
  }

  public static async Task Should_print_enum_result_from_query_endpoint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<VtrShadeQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["vtr-shade-query"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("Light");
  }

  public static async Task Should_write_user_struct_result()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("vtr-spot").WithHandler(() => new VtrSpot(3, 4)).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["vtr-spot"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.ShouldContain("3");
    testTerminal.Output.ShouldContain("4");
  }

  public static async Task Should_write_nothing_for_null_nullable_enum_result()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("vtr-maybe").WithHandler(() => (VtrShade?)null).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["vtr-maybe"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBeEmpty();
  }
}

}

public enum VtrShade { Light, Dark }

public readonly record struct VtrSpot(int X, int Y);

public static class VtrHandlers
{
  public static VtrShade Pick() => VtrShade.Dark;
}

[NuruRoute("vtr-shade-query", Description = "Returns an enum")]
public sealed class VtrShadeQuery : IQuery<VtrShade>
{
  public sealed class Handler : IRequestHandler<VtrShadeQuery, VtrShade>
  {
    public ValueTask<VtrShade> Handle(VtrShadeQuery query, CancellationToken cancellationToken) =>
      ValueTask.FromResult(VtrShade.Light);
  }
}
