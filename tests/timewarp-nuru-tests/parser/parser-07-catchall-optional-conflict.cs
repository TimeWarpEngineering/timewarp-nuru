#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser rejection of catch-all and optional parameter conflicts.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// NURU_S004: optional and catch-all parameters cannot coexist, because it is irresolvable where the optional
// ends and the catch-all begins ("run myfile.sh arg1 arg2": is myfile.sh the script or the first catch-all argument?).
// A required parameter before a catch-all is fine: it is always consumed first.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class CatchAllOptionalConflictTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CatchAllOptionalConflictTests>();

  public static async Task Should_reject_optional_before_catchall()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script?} {*args}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError mixedCatchAllWithOptionalError = (MixedCatchAllWithOptionalError)patternException.SemanticErrors[0];
    mixedCatchAllWithOptionalError.CatchAllParam.ShouldBe("args");
    mixedCatchAllWithOptionalError.OptionalParams.ShouldContain("script");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_required_before_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("execute {script} {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher scriptParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    scriptParameterMatcher.Name.ShouldBe("script");
    scriptParameterMatcher.IsOptional.ShouldBeFalse();
    scriptParameterMatcher.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_allow_catchall_only()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("passthrough {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_multiple_params_with_optional_and_catchall()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {cmd} {arg?} {*rest}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError mixedCatchAllWithOptionalError = (MixedCatchAllWithOptionalError)patternException.SemanticErrors[0];
    mixedCatchAllWithOptionalError.CatchAllParam.ShouldBe("rest");
    mixedCatchAllWithOptionalError.OptionalParams.ShouldContain("arg");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_typed_optional_with_catchall()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("process {id:int?} {*args}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError mixedCatchAllWithOptionalError = (MixedCatchAllWithOptionalError)patternException.SemanticErrors[0];
    mixedCatchAllWithOptionalError.CatchAllParam.ShouldBe("args");
    mixedCatchAllWithOptionalError.OptionalParams.ShouldContain("id");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_multiple_required_with_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("copy {source} {dest} {*options}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.PositionalMatchers.Count.ShouldBe(4);

    ParameterMatcher sourceParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    sourceParameterMatcher.IsOptional.ShouldBeFalse();

    ParameterMatcher destParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    destParameterMatcher.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_optional_catchall_syntax()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env?} {*files}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError mixedCatchAllWithOptionalError = (MixedCatchAllWithOptionalError)patternException.SemanticErrors[0];
    mixedCatchAllWithOptionalError.CatchAllParam.ShouldBe("files");
    mixedCatchAllWithOptionalError.OptionalParams.ShouldContain("env");

    await Task.CompletedTask;
  }
}

}
