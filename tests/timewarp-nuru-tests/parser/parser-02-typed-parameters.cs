#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of typed route parameters.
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
public class TypedParameterParsingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TypedParameterParsingTests>();

  public static async Task Should_parse_int_typed_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("delay {ms:int}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);
    compiledRoute.OptionMatchers.Count.ShouldBe(0);

    compiledRoute.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("ms");
    parameterMatcher.Constraint.ShouldBe("int");
    parameterMatcher.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_double_typed_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("calculate {value:double}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("value");
    parameterMatcher.Constraint.ShouldBe("double");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_datetime_typed_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("schedule {when:DateTime}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("when");
    parameterMatcher.Constraint.ShouldBe("DateTime");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_typed_parameters()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("range {start:int} {end:int}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher startParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    startParameterMatcher.Name.ShouldBe("start");
    startParameterMatcher.Constraint.ShouldBe("int");

    ParameterMatcher endParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    endParameterMatcher.Name.ShouldBe("end");
    endParameterMatcher.Constraint.ShouldBe("int");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_typed_parameter_with_description()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("wait {ms:int|Milliseconds to wait}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("ms");
    parameterMatcher.Constraint.ShouldBe("int");
    parameterMatcher.Description.ShouldBe("Milliseconds to wait");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_typed_and_untyped_parameters()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("deploy {env} {replicas:int}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher envParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    envParameterMatcher.Name.ShouldBe("env");
    envParameterMatcher.Constraint.ShouldBeNull();

    ParameterMatcher replicasParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    replicasParameterMatcher.Name.ShouldBe("replicas");
    replicasParameterMatcher.Constraint.ShouldBe("int");

    await Task.CompletedTask;
  }
}

}
