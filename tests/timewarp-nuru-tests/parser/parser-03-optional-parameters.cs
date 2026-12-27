#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of optional route parameters.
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
public class OptionalParameterParsingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionalParameterParsingTests>();

  public static async Task Should_parse_single_optional_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("greet {name?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);
    compiledRoute.OptionMatchers.Count.ShouldBe(0);

    compiledRoute.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("name");
    parameterMatcher.IsOptional.ShouldBeTrue();
    parameterMatcher.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_typed_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("delay {ms:int?}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("ms");
    parameterMatcher.Constraint.ShouldBe("int?");
    parameterMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_required_parameter_before_optional()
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

  public static async Task Should_report_only_the_first_required_segment_and_keep_optional_state()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("move {from?} now to here {dest?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBe(2);
    patternException.SemanticErrors[0].ShouldBeOfType<OptionalBeforeRequiredError>().RequiredParam.ShouldBe("now");
    patternException.SemanticErrors[1].ShouldBeOfType<ConflictingOptionalParametersError>();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_consecutive_optional_parameters()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("configure {env?} {region?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError conflictingOptionalParametersError = (ConflictingOptionalParametersError)patternException.SemanticErrors[0];
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("env");
    conflictingOptionalParametersError.ConflictingParameters.ShouldContain("region");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_parameter_with_description()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("greet {name?|Person to greet}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("name");
    parameterMatcher.IsOptional.ShouldBeTrue();
    parameterMatcher.Description.ShouldBe("Person to greet");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_typed_parameter_with_description()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("wait {ms:int?|Milliseconds to wait}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("ms");
    parameterMatcher.Constraint.ShouldBe("int?");
    parameterMatcher.IsOptional.ShouldBeTrue();
    parameterMatcher.Description.ShouldBe("Milliseconds to wait");

    await Task.CompletedTask;
  }
}

}
