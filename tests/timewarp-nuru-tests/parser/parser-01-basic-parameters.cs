#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of basic route parameters.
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
public class BasicParameterParsingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BasicParameterParsingTests>();

  public static async Task Should_parse_single_required_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("greet {name}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);
    compiledRoute.OptionMatchers.Count.ShouldBe(0);

    compiledRoute.PositionalMatchers[0].ShouldBeOfType<LiteralMatcher>();
    LiteralMatcher literalMatcher = (LiteralMatcher)compiledRoute.PositionalMatchers[0];
    literalMatcher.Value.ShouldBe("greet");

    compiledRoute.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("name");
    parameterMatcher.IsOptional.ShouldBeFalse();
    parameterMatcher.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_required_parameters()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("copy {source} {dest}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);
    compiledRoute.OptionMatchers.Count.ShouldBe(0);

    ((LiteralMatcher)compiledRoute.PositionalMatchers[0]).Value.ShouldBe("copy");
    ((ParameterMatcher)compiledRoute.PositionalMatchers[1]).Name.ShouldBe("source");
    ((ParameterMatcher)compiledRoute.PositionalMatchers[2]).Name.ShouldBe("dest");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_literals_and_parameters()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("deploy {env} to {region}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(4);

    ((LiteralMatcher)compiledRoute.PositionalMatchers[0]).Value.ShouldBe("deploy");
    ((ParameterMatcher)compiledRoute.PositionalMatchers[1]).Name.ShouldBe("env");
    ((LiteralMatcher)compiledRoute.PositionalMatchers[2]).Value.ShouldBe("to");
    ((ParameterMatcher)compiledRoute.PositionalMatchers[3]).Name.ShouldBe("region");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_parameter_with_description()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("greet {name|Person to greet}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);

    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("name");
    parameterMatcher.Description.ShouldBe("Person to greet");

    await Task.CompletedTask;
  }
}

}
