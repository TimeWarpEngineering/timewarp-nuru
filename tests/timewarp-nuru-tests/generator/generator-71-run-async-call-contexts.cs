#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 547: RunAsync() was intercepted only when the call sat in a statement shape the DSL
// interpreter walks (await x; var y = await x; return await x;). Other ordinary C# compiled, then
// threw "RunAsync was not intercepted" at runtime, for example (await app.RunAsync(args)).ShouldBe(0).
// Each test here runs RunAsync() in one such context and checks the handler ran. Review round 1
// added a local reassigned to a second app and app?.RunAsync(...); review round 2 a lambda that
// assigns the captured local its own app.
#endregion

#region Design
// Runtime tests, multi-included in the CI assembly: an unintercepted call throws, so a passing test
// proves the generator emitted an interceptor for that call site. Every app uses Map("...") with a
// gen71-prefixed route so no other test file's endpoints reach it.
// Each RunAsync call binds to the app the local holds at that point; binding through the final value would put a call on the second app and emit two interceptors for one call site.
// app?.RunAsync(...) is a member binding, not a member access.
// A lambda's own interpretation binds its call; the outer walk must not bind it to the app the local held before the lambda ran.
// An earlier await keeps the return await from being redundant (RCS1174).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen71RunAsyncCallContexts
{

[TestTag("Generator")]
public class RunAsyncCallContextTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RunAsyncCallContextTests>();

  public static async Task Should_intercept_parenthesized_await_used_as_receiver()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 parenthesized").AsCommand().Done()
      .Build();

    (await nuruApp.RunAsync(["gen71-work"])).ShouldBe(0);
    testTerminal.OutputContains("gen71 parenthesized").ShouldBeTrue();
  }

  public static async Task Should_intercept_await_passed_as_method_argument()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 argument").AsCommand().Done()
      .Build();

    List<int> exitCodes = [];
    exitCodes.Add(await nuruApp.RunAsync(["gen71-work"]));

    exitCodes.ShouldBe([0]);
    testTerminal.OutputContains("gen71 argument").ShouldBeTrue();
  }

  public static async Task Should_intercept_both_ternary_branches()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-yes").WithHandler(() => "gen71 yes").AsCommand().Done()
      .Map("gen71-no").WithHandler(() => "gen71 no").AsCommand().Done()
      .Build();

    int yes = Environment.ProcessId > 0 ? await nuruApp.RunAsync(["gen71-yes"]) : await nuruApp.RunAsync(["gen71-no"]);
    int no = Environment.ProcessId < 0 ? await nuruApp.RunAsync(["gen71-yes"]) : await nuruApp.RunAsync(["gen71-no"]);

    yes.ShouldBe(0);
    no.ShouldBe(0);
    testTerminal.OutputContains("gen71 yes").ShouldBeTrue();
    testTerminal.OutputContains("gen71 no").ShouldBeTrue();
  }

  public static async Task Should_intercept_configure_await_false()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 configure-await").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["gen71-work"]).ConfigureAwait(false);
    (await nuruApp.RunAsync(["gen71-work"]).ConfigureAwait(false)).ShouldBe(0);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("gen71 configure-await").ShouldBeTrue();
  }

  public static async Task Should_intercept_return_await()
  {
    using TestTerminal testTerminal = new();

    int exitCode = await RunReturnAwait(testTerminal);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("gen71 return").ShouldBeTrue();
  }

  public static async Task Should_intercept_expression_bodied_member()
  {
    using TestTerminal testTerminal = new();

    int exitCode = await RunExpressionBodied(testTerminal);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("gen71 expression-bodied").ShouldBeTrue();
  }

  public static async Task Should_intercept_inside_a_lambda_and_through_null_forgiving()
  {
    using TestTerminal testTerminal = new();
    NuruApp? nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 lambda").AsCommand().Done()
      .Build();

    Func<Task<int>> run = () => nuruApp!.RunAsync(["gen71-work"]);

    int exitCode = await run();

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("gen71 lambda").ShouldBeTrue();
  }

  public static async Task Should_intercept_parenthesized_build_chain()
  {
    using TestTerminal testTerminal = new();

    (await NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 chain").AsCommand().Done()
      .Build()
      .RunAsync(["gen71-work"])).ShouldBe(0);
    testTerminal.OutputContains("gen71 chain").ShouldBeTrue();
  }

  public static async Task Should_bind_each_call_to_the_app_the_local_holds_at_that_point()
  {
    using TestTerminal firstTestTerminal = new();
    using TestTerminal secondTestTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(firstTestTerminal)
      .Map("gen71-first").WithHandler(() => "gen71 first app").AsCommand().Done()
      .Build();

    int firstStatement = await nuruApp.RunAsync(["gen71-first"]);
    (await nuruApp.RunAsync(["gen71-first"])).ShouldBe(0);

    nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(secondTestTerminal)
      .Map("gen71-second").WithHandler(() => "gen71 second app").AsCommand().Done()
      .Build();

    int secondStatement = await nuruApp.RunAsync(["gen71-second"]);
    (await nuruApp.RunAsync(["gen71-second"])).ShouldBe(0);

    firstStatement.ShouldBe(0);
    secondStatement.ShouldBe(0);
    firstTestTerminal.OutputContains("gen71 first app").ShouldBeTrue();
    secondTestTerminal.OutputContains("gen71 second app").ShouldBeTrue();
  }

  public static async Task Should_intercept_conditional_access()
  {
    using TestTerminal testTerminal = new();
    NuruApp? nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 conditional").AsCommand().Done()
      .Build();

    int exitCode = await (nuruApp?.RunAsync(["gen71-work"]) ?? Task.FromResult(1));

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("gen71 conditional").ShouldBeTrue();
  }

  public static async Task Should_run_the_app_a_lambda_assigns_to_a_captured_local()
  {
    using TestTerminal firstTestTerminal = new();
    using TestTerminal secondTestTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(firstTestTerminal)
      .Map("gen71-first").WithHandler(() => "gen71 outer app").AsCommand().Done()
      .Build();

    Func<Task<int>> rebuild = () =>
    {
      nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(secondTestTerminal)
        .Map("gen71-second").WithHandler(() => "gen71 lambda app").AsCommand().Done()
        .Build();
      return nuruApp.RunAsync(["gen71-second"]);
    };

    int outer = await nuruApp.RunAsync(["gen71-first"]);
    int inner = await rebuild();

    outer.ShouldBe(0);
    inner.ShouldBe(0);
    firstTestTerminal.OutputContains("gen71 outer app").ShouldBeTrue();
    secondTestTerminal.OutputContains("gen71 lambda app").ShouldBeTrue();
  }

  private static async Task<int> RunReturnAwait(TestTerminal testTerminal)
  {
    await Task.Yield();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 return").AsCommand().Done()
      .Build();

    return await nuruApp.RunAsync(["gen71-work"]);
  }

  private static Task<int> RunExpressionBodied(TestTerminal testTerminal) =>
    NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("gen71-work").WithHandler(() => "gen71 expression-bodied").AsCommand().Done()
      .Build()
      .RunAsync(["gen71-work"]);
}

}
