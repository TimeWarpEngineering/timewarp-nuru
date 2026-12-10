#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of the end-of-options separator.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// The -- separator marks the end of options and treats everything after it as literal arguments.
// End-of-options must be followed by a catch-all parameter (NURU_S007). No options are allowed after it (NURU_S008).
// Only a catch-all is allowed after --: not regular, optional, or typed parameters. Only one separator is allowed,
// only one catch-all, and nothing can follow the catch-all. A standalone -- with no catch-all is invalid.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class EndOfOptionsParserTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EndOfOptionsParserTests>();

  public static async Task Should_parse_end_of_options_with_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run -- {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_required_param_then_end_of_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("execute {script} -- {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_end_of_options_without_catchall()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run --")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_options_after_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run -- {*args} --verbose")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_allow_options_before_end_of_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("docker run --detach -- {*cmd}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher detachOptionMatcher = compiledRoute.OptionMatchers[0];
    detachOptionMatcher.MatchPattern.ShouldBe("--detach");
    compiledRoute.HasCatchAll.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_non_catchall_after_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("exec -- {param}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_double_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("exec -- {*args} -- {*more}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_parse_standalone_end_of_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("-- {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_optional_param_after_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("exec -- {param?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_typed_param_after_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("exec -- {param:int}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_multiple_params_after_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("exec -- {*args} {other}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_standalone_separator_without_catchall()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }
}

}
