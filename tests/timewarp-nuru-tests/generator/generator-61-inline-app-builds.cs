#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that every Build() call gets its own capabilities catalog, whatever statement or member it sits in.
#endregion

#region Design
// Built-in routes (--help, --version, ...) are not in the catalog; user routes are, in order.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.InlineAppBuilds
{

[TestTag("Generator")]
public class InlineAppBuildTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InlineAppBuildTests>();

  public static async Task Should_attach_its_own_catalog_to_each_of_three_apps_in_one_method()
  {
    NuruApp firstNuruApp = NuruApp.CreateBuilder()
      .Map("iab-first").WithHandler(() => "first").AsQuery().Done()
      .Build();

    NuruApp secondNuruApp = NuruApp.CreateBuilder()
      .Map("iab-second {name}").WithHandler((string name) => name).AsQuery().Done()
      .Map("iab-second-extra").WithHandler(() => "extra").AsCommand().Done()
      .Build();

    List<NuruApp> looped = [];
    foreach (string _ in new[] { "a", "b" })
    {
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .Map("iab-looped").WithHandler(() => "looped").AsQuery().Done()
        .Build();
      looped.Add(nuruApp);
    }

    Patterns(firstNuruApp).ShouldBe(["iab-first"]);
    Patterns(secondNuruApp).ShouldBe(["iab-second {name}", "iab-second-extra"]);
    looped.Count.ShouldBe(2);
    foreach (NuruApp appNuruApp in looped)
      Patterns(appNuruApp).ShouldBe(["iab-looped"]);

    await Task.CompletedTask;
  }

  public static async Task Should_dispatch_each_inline_app_to_its_own_routes()
  {
    using TestTerminal firstTestTerminal = new();
    NuruApp firstNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(firstTestTerminal)
      .Map("iab-run").WithHandler(() => "from-first").AsQuery().Done()
      .Build();

    using TestTerminal secondTestTerminal = new();
    NuruApp secondNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(secondTestTerminal)
      .Map("iab-run").WithHandler(() => "from-second").AsQuery().Done()
      .Build();

    int firstExit = await firstNuruApp.RunAsync(["iab-run"]);
    int secondExit = await secondNuruApp.RunAsync(["iab-run"]);

    firstExit.ShouldBe(0);
    secondExit.ShouldBe(0);
    firstTestTerminal.Output.ShouldContain("from-first");
    firstTestTerminal.Output.ShouldNotContain("from-second");
    secondTestTerminal.Output.ShouldContain("from-second");
    secondTestTerminal.Output.ShouldNotContain("from-first");
  }

  public static async Task Should_attach_a_catalog_inside_if_using_and_lock_bodies()
  {
    NuruApp? inIfNuruApp = null;
    if (Environment.ProcessId > 0)
    {
      inIfNuruApp = NuruApp.CreateBuilder()
        .Map("iab-if").WithHandler(() => "if").AsQuery().Done()
        .Build();
    }

    NuruApp inUsingNuruApp;
    using (TestTerminal testTerminal = new())
    {
      inUsingNuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("iab-using").WithHandler(() => "using").AsQuery().Done()
        .Build();
    }

    NuruApp inLockNuruApp;
    lock (LockObject)
    {
      inLockNuruApp = NuruApp.CreateBuilder()
        .Map("iab-lock").WithHandler(() => "lock").AsQuery().Done()
        .Build();
    }

    NuruApp inForNuruApp = null!;
    for (int i = 0; i < 1; i++)
    {
      inForNuruApp = NuruApp.CreateBuilder()
        .Map("iab-for").WithHandler(() => "for").AsQuery().Done()
        .Build();
    }

    inIfNuruApp.ShouldNotBeNull();
    Patterns(inIfNuruApp).ShouldBe(["iab-if"]);
    Patterns(inUsingNuruApp).ShouldBe(["iab-using"]);
    Patterns(inLockNuruApp).ShouldBe(["iab-lock"]);
    Patterns(inForNuruApp).ShouldBe(["iab-for"]);

    await Task.CompletedTask;
  }

  public static async Task Should_attach_a_catalog_in_lambdas_and_local_functions()
  {
    Func<NuruApp> expressionLambda = () => NuruApp.CreateBuilder()
      .Map("iab-expression-lambda").WithHandler(() => "x").AsQuery().Done()
      .Build();

    Func<NuruApp> blockLambda = () =>
    {
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .Map("iab-block-lambda").WithHandler(() => "x").AsQuery().Done()
        .Build();
      return nuruApp;
    };

    Patterns(expressionLambda()).ShouldBe(["iab-expression-lambda"]);
    Patterns(blockLambda()).ShouldBe(["iab-block-lambda"]);
    Patterns(LocalBlock()).ShouldBe(["iab-local-block"]);
    Patterns(LocalExpression()).ShouldBe(["iab-local-expression"]);
    Patterns(Argument(NuruApp.CreateBuilder()
      .Map("iab-argument").WithHandler(() => "x").AsQuery().Done()
      .Build())).ShouldBe(["iab-argument"]);

    await Task.CompletedTask;

    static NuruApp LocalBlock()
    {
      return NuruApp.CreateBuilder()
        .Map("iab-local-block").WithHandler(() => "x").AsQuery().Done()
        .Build();
    }

    static NuruApp LocalExpression() => NuruApp.CreateBuilder()
      .Map("iab-local-expression").WithHandler(() => "x").AsQuery().Done()
      .Build();
  }

  public static async Task Should_attach_a_catalog_in_expression_bodied_members()
  {
    Patterns(ExpressionBodiedMethod()).ShouldBe(["iab-expression-method"]);
    Patterns(ExpressionBodiedPropertyNuruApp).ShouldBe(["iab-expression-property"]);

    await Task.CompletedTask;
  }

  private static readonly object LockObject = new();

  private static NuruApp ExpressionBodiedMethod() => NuruApp.CreateBuilder()
    .Map("iab-expression-method").WithHandler(() => "x").AsQuery().Done()
    .Build();

  private static NuruApp ExpressionBodiedPropertyNuruApp => NuruApp.CreateBuilder()
    .Map("iab-expression-property").WithHandler(() => "x").AsQuery().Done()
    .Build();

  private static NuruApp Argument(NuruApp nuruApp) => nuruApp;

  private static string[] Patterns(NuruApp nuruApp) => [.. nuruApp.CapabilitiesResponse.Endpoints.Select(e => e.Pattern)];
}

}
