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
    CompiledRoute compiledRoute = PatternParser.Parse("deploy {env} {tag?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher envParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    envParameterMatcher.Name.ShouldBe("env");
    envParameterMatcher.IsOptional.ShouldBeFalse();

    ParameterMatcher tagParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    tagParameterMatcher.Name.ShouldBe("tag");
    tagParameterMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_two_consecutive_optionals()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env?} {version?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError conflictingOptionalParametersError = (ConflictingOptionalParametersError)patternException.SemanticErrors[0];
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("env");
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("version");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_three_consecutive_optionals()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script?} {arg1?} {arg2?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError conflictingOptionalParametersError = (ConflictingOptionalParametersError)patternException.SemanticErrors[0];
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("script");
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("arg1");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_single_optional_only()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("status {format?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);

    ParameterMatcher formatParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    formatParameterMatcher.Name.ShouldBe("format");
    formatParameterMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_optional_before_required()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script} {arg?} {timeout}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<OptionalBeforeRequiredError>();

    OptionalBeforeRequiredError optionalBeforeRequiredError = (OptionalBeforeRequiredError)patternException.SemanticErrors[0];
    optionalBeforeRequiredError.OptionalParam.ShouldBe("arg");
    optionalBeforeRequiredError.RequiredParam.ShouldBe("timeout");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_required_then_optional()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("backup {source} {dest?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher sourceParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    sourceParameterMatcher.IsOptional.ShouldBeFalse();

    ParameterMatcher destParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    destParameterMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_typed_consecutive_optionals()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("process {id:int?} {priority:int?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError conflictingOptionalParametersError = (ConflictingOptionalParametersError)patternException.SemanticErrors[0];
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("id");
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("priority");

    await Task.CompletedTask;
  }
}

}
