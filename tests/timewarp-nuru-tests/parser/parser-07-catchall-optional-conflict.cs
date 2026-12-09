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
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script?} {*args}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError error = (MixedCatchAllWithOptionalError)exception.SemanticErrors[0];
    error.CatchAllParam.ShouldBe("args");
    error.OptionalParams.ShouldContain("script");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_required_before_catchall()
  {
    CompiledRoute route = PatternParser.Parse("execute {script} {*args}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher scriptParam = (ParameterMatcher)route.PositionalMatchers[1];
    scriptParam.Name.ShouldBe("script");
    scriptParam.IsOptional.ShouldBeFalse();
    scriptParam.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_allow_catchall_only()
  {
    CompiledRoute route = PatternParser.Parse("passthrough {*args}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.CatchAllParameterName.ShouldBe("args");
    route.PositionalMatchers.Count.ShouldBe(2);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_multiple_params_with_optional_and_catchall()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {cmd} {arg?} {*rest}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError error = (MixedCatchAllWithOptionalError)exception.SemanticErrors[0];
    error.CatchAllParam.ShouldBe("rest");
    error.OptionalParams.ShouldContain("arg");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_typed_optional_with_catchall()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("process {id:int?} {*args}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError error = (MixedCatchAllWithOptionalError)exception.SemanticErrors[0];
    error.CatchAllParam.ShouldBe("args");
    error.OptionalParams.ShouldContain("id");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_multiple_required_with_catchall()
  {
    CompiledRoute route = PatternParser.Parse("copy {source} {dest} {*options}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.PositionalMatchers.Count.ShouldBe(4);

    ParameterMatcher sourceParam = (ParameterMatcher)route.PositionalMatchers[1];
    sourceParam.IsOptional.ShouldBeFalse();

    ParameterMatcher destParam = (ParameterMatcher)route.PositionalMatchers[2];
    destParam.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_optional_catchall_syntax()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env?} {*files}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    MixedCatchAllWithOptionalError error = (MixedCatchAllWithOptionalError)exception.SemanticErrors[0];
    error.CatchAllParam.ShouldBe("files");
    error.OptionalParams.ShouldContain("env");

    await Task.CompletedTask;
  }
}

}
