#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser handling of consecutive optional parameters.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// NURU_S002: only one optional positional parameter is allowed, because consecutive optionals make parsing ambiguous
// ("deploy v2.0": is v2.0 the env or the version?).
// The validator reports the first conflicting pair and stops there, so later parameters are not named.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class ConsecutiveOptionalParametersTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ConsecutiveOptionalParametersTests>();

  public static async Task Should_allow_single_optional_at_end()
  {
    CompiledRoute route = PatternParser.Parse("deploy {env} {tag?}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher envParam = (ParameterMatcher)route.PositionalMatchers[1];
    envParam.Name.ShouldBe("env");
    envParam.IsOptional.ShouldBeFalse();

    ParameterMatcher tagParam = (ParameterMatcher)route.PositionalMatchers[2];
    tagParam.Name.ShouldBe("tag");
    tagParam.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_two_consecutive_optionals()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env?} {version?}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError error = (ConflictingOptionalParametersError)exception.SemanticErrors[0];
    error.ConflictingParameters.ShouldContain("env");
    error.ConflictingParameters.ShouldContain("version");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_three_consecutive_optionals()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script?} {arg1?} {arg2?}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError error = (ConflictingOptionalParametersError)exception.SemanticErrors[0];
    error.ConflictingParameters.ShouldContain("script");
    error.ConflictingParameters.ShouldContain("arg1");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_single_optional_only()
  {
    CompiledRoute route = PatternParser.Parse("status {format?}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(2);

    ParameterMatcher formatParam = (ParameterMatcher)route.PositionalMatchers[1];
    formatParam.Name.ShouldBe("format");
    formatParam.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_optional_before_required()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script} {arg?} {timeout}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<OptionalBeforeRequiredError>();

    OptionalBeforeRequiredError optError = (OptionalBeforeRequiredError)exception.SemanticErrors[0];
    optError.OptionalParam.ShouldBe("arg");
    optError.RequiredParam.ShouldBe("timeout");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_required_then_optional()
  {
    CompiledRoute route = PatternParser.Parse("backup {source} {dest?}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher sourceParam = (ParameterMatcher)route.PositionalMatchers[1];
    sourceParam.IsOptional.ShouldBeFalse();

    ParameterMatcher destParam = (ParameterMatcher)route.PositionalMatchers[2];
    destParam.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_typed_consecutive_optionals()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("process {id:int?} {priority:int?}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError error = (ConflictingOptionalParametersError)exception.SemanticErrors[0];
    error.ConflictingParameters.ShouldContain("id");
    error.ConflictingParameters.ShouldContain("priority");

    await Task.CompletedTask;
  }
}

}
