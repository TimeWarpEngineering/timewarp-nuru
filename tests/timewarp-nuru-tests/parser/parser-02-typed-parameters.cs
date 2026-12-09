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
    CompiledRoute route = PatternParser.Parse("delay {ms:int}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(2);
    route.OptionMatchers.Count.ShouldBe(0);

    route.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("ms");
    param.Constraint.ShouldBe("int");
    param.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_double_typed_parameter()
  {
    CompiledRoute route = PatternParser.Parse("calculate {value:double}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("value");
    param.Constraint.ShouldBe("double");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_datetime_typed_parameter()
  {
    CompiledRoute route = PatternParser.Parse("schedule {when:DateTime}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("when");
    param.Constraint.ShouldBe("DateTime");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_typed_parameters()
  {
    CompiledRoute route = PatternParser.Parse("range {start:int} {end:int}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher startParam = (ParameterMatcher)route.PositionalMatchers[1];
    startParam.Name.ShouldBe("start");
    startParam.Constraint.ShouldBe("int");

    ParameterMatcher endParam = (ParameterMatcher)route.PositionalMatchers[2];
    endParam.Name.ShouldBe("end");
    endParam.Constraint.ShouldBe("int");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_typed_parameter_with_description()
  {
    CompiledRoute route = PatternParser.Parse("wait {ms:int|Milliseconds to wait}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("ms");
    param.Constraint.ShouldBe("int");
    param.Description.ShouldBe("Milliseconds to wait");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_typed_and_untyped_parameters()
  {
    CompiledRoute route = PatternParser.Parse("deploy {env} {replicas:int}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher envParam = (ParameterMatcher)route.PositionalMatchers[1];
    envParam.Name.ShouldBe("env");
    envParam.Constraint.ShouldBeNull();

    ParameterMatcher replicasParam = (ParameterMatcher)route.PositionalMatchers[2];
    replicasParam.Name.ShouldBe("replicas");
    replicasParam.Constraint.ShouldBe("int");

    await Task.CompletedTask;
  }
}

}
