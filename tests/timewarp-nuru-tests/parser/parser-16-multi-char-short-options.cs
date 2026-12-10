#!/usr/bin/env -S dotnet --

#region Purpose
// Regression tests for kanban 454-005/454-014: multi-character single-dash options
// (-bl, -verbosity) are supported end-to-end (the lexer supported them since Oct 2025
// but the parser rejected them), and OptionMatcher matches declared forms EXACTLY —
// the undocumented POSIX-grouping heuristic (-e matched -help via Contains) is removed.
#endregion

#region Design
// A short option like -e previously matched any -xyz that contains the letter e.
// Boolean flags bound to a handler parameter stay optional: presence binds true, absence binds false. The unbound
// two-route discriminator case is covered by Should_route_unbound_short_flag_as_discriminator_two_routes.
// "p16-build -bl" and "p16-build" must not shadow each other.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class MultiCharShortOptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MultiCharShortOptionTests>();

  public static async Task Should_parse_multi_char_short_flag()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build -bl");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);
    compiledRoute.OptionMatchers[0].MatchPattern.ShouldBe("-bl");
    compiledRoute.OptionMatchers[0].ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multi_char_short_with_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build -verbosity {level}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);
    compiledRoute.OptionMatchers[0].MatchPattern.ShouldBe("-verbosity");
    compiledRoute.OptionMatchers[0].ExpectsValue.ShouldBeTrue();
    compiledRoute.OptionMatchers[0].ParameterName.ShouldBe("level");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_long_option_with_multi_char_short_alias()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --binary-log,-bl");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);
    compiledRoute.OptionMatchers[0].MatchPattern.ShouldBe("--binary-log");
    compiledRoute.OptionMatchers[0].AlternateForm.ShouldBe("-bl");

    await Task.CompletedTask;
  }

  public static async Task Should_match_short_forms_exactly_not_grouped()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("show --edit,-e");
    OptionMatcher optionMatcher = compiledRoute.OptionMatchers[0];

    optionMatcher.TryMatch("--edit", out _).ShouldBeTrue();
    optionMatcher.TryMatch("-e", out _).ShouldBeTrue();

    optionMatcher.TryMatch("-help", out _).ShouldBeFalse();
    optionMatcher.TryMatch("-ea", out _).ShouldBeFalse();
    optionMatcher.TryMatch("-verbose", out _).ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_not_cross_match_multi_char_and_single_char_shorts()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build -bl");
    OptionMatcher optionMatcher = compiledRoute.OptionMatchers[0];

    optionMatcher.TryMatch("-bl", out _).ShouldBeTrue();
    optionMatcher.TryMatch("-b", out _).ShouldBeFalse();
    optionMatcher.TryMatch("-l", out _).ShouldBeFalse();
    optionMatcher.TryMatch("-blx", out _).ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_route_multi_char_short_end_to_end()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("p16-build -bl").WithHandler((bool bl) => bl ? "binary-log-on" : "binary-log-off").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["p16-build", "-bl"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("binary-log-on").ShouldBeTrue();

    testTerminal.ClearOutput();
    exitCode = await nuruApp.RunAsync(["p16-build"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("binary-log-off").ShouldBeTrue();
  }

  public static async Task Should_route_unbound_short_flag_as_discriminator_two_routes()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("p16-build -bl").WithHandler(() => "binary-log-on").AsQuery().Done()
      .Map("p16-build").WithHandler(() => "plain-build").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["p16-build", "-bl"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("binary-log-on").ShouldBeTrue();
    testTerminal.OutputContains("plain-build").ShouldBeFalse();

    testTerminal.ClearOutput();
    exitCode = await nuruApp.RunAsync(["p16-build"]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("plain-build").ShouldBeTrue();
    testTerminal.OutputContains("binary-log-on").ShouldBeFalse();
  }
}

}
