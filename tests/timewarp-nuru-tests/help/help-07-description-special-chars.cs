#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Regression test for kanban 454-002: HelpEmitter emitted the app description into a
// GENERATED interpolated string without escaping braces, so a description containing
// route syntax like "greet {name}" produced $"  greet {name}" -> CS0103 and the
// generated code did not compile. Same latent issue for quotes/backslashes in the
// version string. The mere presence of these apps in the compilation exercises the
// emitter; the assertions verify the text renders verbatim.
#endregion

#region Design
// Descriptions containing route-syntax braces, quotes or backslashes are emitted as plain literals and must
// render verbatim, not as interpolation holes.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class DescriptionSpecialCharsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DescriptionSpecialCharsTests>();

  public static async Task Should_render_app_description_containing_braces()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("bracesapp")
      .WithDescription("Demo CLI: use greet {name} to say hello")
      .Map("h07-greet {name}").WithHandler((string name) => $"Hello {name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("use greet {name} to say hello").ShouldBeTrue("App description with braces should render verbatim");
  }

  public static async Task Should_render_app_description_containing_quotes_and_backslashes()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("quotesapp")
      .WithDescription("Say \"hello\" via C:\\tools")
      .Map("h07-quote").WithHandler(() => "ok").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Say \"hello\" via C:\\tools").ShouldBeTrue("App description with quotes/backslashes should render verbatim");
  }

  public static async Task Should_render_inline_option_descriptions_with_value_fallback()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("h07-copy --input {file|Input: a/b.txt} --mode|Pick: fast, slow! {mode|Ignored}")
      .WithHandler((string file, string mode) => $"{file} {mode}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["h07-copy", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Input: a/b.txt").ShouldBeTrue();
    testTerminal.OutputContains("Pick: fast, slow!").ShouldBeTrue();
    testTerminal.OutputContains("Ignored").ShouldBeFalse();
  }

  public static async Task Should_render_route_description_containing_braces()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("routedescapp")
      .Map("h07-deploy {env}").WithHandler((string env) => $"Deployed {env}").WithDescription("Deploy: pass {env} like prod").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("pass {env} like prod").ShouldBeTrue("Route description with braces should render verbatim");
  }
}

}
