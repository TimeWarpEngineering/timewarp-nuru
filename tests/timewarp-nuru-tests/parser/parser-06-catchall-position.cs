#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser rules on where a catch-all parameter may appear.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// NURU_S003: a catch-all must be the last positional parameter, since it consumes all remaining arguments.
// Options are parsed by prefix (-- or -), not positionally, so they do not conflict with a catch-all.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class CatchAllPositionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CatchAllPositionTests>();

  public static async Task Should_allow_catchall_at_end()
  {
    CompiledRoute route = PatternParser.Parse("docker run {*args}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.CatchAllParameterName.ShouldBe("args");
    route.PositionalMatchers.Count.ShouldBe(3);

    await Task.CompletedTask;
  }

  public static async Task Should_allow_parameters_then_catchall()
  {
    CompiledRoute route = PatternParser.Parse("execute {script} {*args}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.CatchAllParameterName.ShouldBe("args");
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher scriptParam = (ParameterMatcher)route.PositionalMatchers[1];
    scriptParam.Name.ShouldBe("script");
    scriptParam.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_before_parameter()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*args} {script}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    CatchAllNotAtEndError error = (CatchAllNotAtEndError)exception.SemanticErrors[0];
    error.CatchAllParameter.ShouldBe("args");
    error.FollowingSegment.ShouldContain("script");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_in_middle()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script} {*args} {timeout}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    CatchAllNotAtEndError error = (CatchAllNotAtEndError)exception.SemanticErrors[0];
    error.CatchAllParameter.ShouldBe("args");
    error.FollowingSegment.ShouldContain("timeout");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_catchall_with_options_after()
  {
    CompiledRoute route = PatternParser.Parse("docker run {*args} --verbose");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.CatchAllParameterName.ShouldBe("args");
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOption = route.OptionMatchers[0];
    verboseOption.MatchPattern.ShouldBe("--verbose");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_multiple_params_then_catchall()
  {
    CompiledRoute route = PatternParser.Parse("copy {source} {dest} {*options}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.PositionalMatchers.Count.ShouldBe(4);

    ParameterMatcher sourceParam = (ParameterMatcher)route.PositionalMatchers[1];
    sourceParam.Name.ShouldBe("source");
    sourceParam.IsCatchAll.ShouldBeFalse();

    ParameterMatcher destParam = (ParameterMatcher)route.PositionalMatchers[2];
    destParam.Name.ShouldBe("dest");
    destParam.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_before_literal()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*args} to server")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    CatchAllNotAtEndError error = (CatchAllNotAtEndError)exception.SemanticErrors[0];
    error.CatchAllParameter.ShouldBe("args");
    error.FollowingSegment.ShouldContain("to");

    await Task.CompletedTask;
  }
}

}
