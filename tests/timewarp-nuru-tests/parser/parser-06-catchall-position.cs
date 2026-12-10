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
    CompiledRoute compiledRoute = PatternParser.Parse("docker run {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    await Task.CompletedTask;
  }

  public static async Task Should_allow_parameters_then_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("execute {script} {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher scriptParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    scriptParameterMatcher.Name.ShouldBe("script");
    scriptParameterMatcher.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_before_parameter()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*args} {script}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    CatchAllNotAtEndError catchAllNotAtEndError = (CatchAllNotAtEndError)patternException.SemanticErrors[0];
    catchAllNotAtEndError.CatchAllParameter.ShouldBe("args");
    catchAllNotAtEndError.FollowingSegment.ShouldContain("script");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_in_middle()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script} {*args} {timeout}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    CatchAllNotAtEndError catchAllNotAtEndError = (CatchAllNotAtEndError)patternException.SemanticErrors[0];
    catchAllNotAtEndError.CatchAllParameter.ShouldBe("args");
    catchAllNotAtEndError.FollowingSegment.ShouldContain("timeout");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_catchall_with_options_after()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("docker run {*args} --verbose");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOptionMatcher = compiledRoute.OptionMatchers[0];
    verboseOptionMatcher.MatchPattern.ShouldBe("--verbose");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_multiple_params_then_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("copy {source} {dest} {*options}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.PositionalMatchers.Count.ShouldBe(4);

    ParameterMatcher sourceParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    sourceParameterMatcher.Name.ShouldBe("source");
    sourceParameterMatcher.IsCatchAll.ShouldBeFalse();

    ParameterMatcher destParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    destParameterMatcher.Name.ShouldBe("dest");
    destParameterMatcher.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_before_literal()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*args} to server")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    CatchAllNotAtEndError catchAllNotAtEndError = (CatchAllNotAtEndError)patternException.SemanticErrors[0];
    catchAllNotAtEndError.CatchAllParameter.ShouldBe("args");
    catchAllNotAtEndError.FollowingSegment.ShouldContain("to");

    await Task.CompletedTask;
  }
}

}
