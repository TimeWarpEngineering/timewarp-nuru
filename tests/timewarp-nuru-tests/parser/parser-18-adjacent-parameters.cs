#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of adjacent parameters in route patterns.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class AdjacentParametersTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AdjacentParametersTests>();

  public static async Task Should_error_on_adjacent_parameters_no_whitespace()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {a}{b}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);
    patternException.ParseErrors.ShouldContain(e => e is AdjacentParametersError);

    AdjacentParametersError adjacentParametersError = patternException.ParseErrors.OfType<AdjacentParametersError>().Single();
    adjacentParametersError.Position.ShouldBe(7);
    adjacentParametersError.Length.ShouldBe(3);

    await Task.CompletedTask;
  }

  public static async Task Should_allow_parameters_separated_by_space()
  {
    Should.NotThrow(() => PatternParser.Parse("run {a} {b}"));

    await Task.CompletedTask;
  }

  public static async Task Should_allow_parameters_separated_by_tab()
  {
    Should.NotThrow(() => PatternParser.Parse("run {a}\t{b}"));

    await Task.CompletedTask;
  }

  public static async Task Should_error_on_three_adjacent_parameters_reports_each_adjacency()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {a}{b}{c}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    int adjacentErrorCount = patternException.ParseErrors.Count(e => e is AdjacentParametersError);
    adjacentErrorCount.ShouldBeGreaterThanOrEqualTo(2);

    AdjacentParametersError[] adjacentErrors = [.. patternException.ParseErrors.OfType<AdjacentParametersError>()];
    adjacentErrors.Length.ShouldBe(2);
    adjacentErrors[0].Position.ShouldBe(7);
    adjacentErrors[0].Length.ShouldBe(3);
    adjacentErrors[1].Position.ShouldBe(10);
    adjacentErrors[1].Length.ShouldBe(3);

    await Task.CompletedTask;
  }

  public static async Task Should_error_on_adjacent_option_parameter_then_top_parameter()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run --opt {a}{b}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.ShouldContain(e => e is AdjacentParametersError);

    AdjacentParametersError adjacentParametersError = patternException.ParseErrors.OfType<AdjacentParametersError>().Single();
    adjacentParametersError.Position.ShouldBe(13);
    adjacentParametersError.Length.ShouldBe(3);

    await Task.CompletedTask;
  }

  public static async Task Should_not_error_on_option_with_parameter_followed_by_spaced_parameter()
  {
    Should.NotThrow(() => PatternParser.Parse("run --opt {a} {b}"));

    await Task.CompletedTask;
  }
}

}
