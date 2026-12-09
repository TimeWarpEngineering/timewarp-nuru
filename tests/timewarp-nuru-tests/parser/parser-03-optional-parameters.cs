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
    CompiledRoute route = PatternParser.Parse("greet {name?}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(2);
    route.OptionMatchers.Count.ShouldBe(0);

    route.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("name");
    param.IsOptional.ShouldBeTrue();
    param.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_typed_parameter()
  {
    CompiledRoute route = PatternParser.Parse("delay {ms:int?}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("ms");
    param.Constraint.ShouldBe("int?");
    param.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_required_parameter_before_optional()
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

  public static async Task Should_reject_consecutive_optional_parameters()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("configure {env?} {region?}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    ConflictingOptionalParametersError error = (ConflictingOptionalParametersError)exception.SemanticErrors[0];
    error.ConflictingParameters.ShouldContain("env");
    error.ConflictingParameters.ShouldContain("region");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_parameter_with_description()
  {
    CompiledRoute route = PatternParser.Parse("greet {name?|Person to greet}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("name");
    param.IsOptional.ShouldBeTrue();
    param.Description.ShouldBe("Person to greet");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_typed_parameter_with_description()
  {
    CompiledRoute route = PatternParser.Parse("wait {ms:int?|Milliseconds to wait}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("ms");
    param.Constraint.ShouldBe("int?");
    param.IsOptional.ShouldBeTrue();
    param.Description.ShouldBe("Milliseconds to wait");

    await Task.CompletedTask;
  }
}

}
