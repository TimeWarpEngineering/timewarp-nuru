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
    CompiledRoute route = PatternParser.Parse("greet {name}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(2);
    route.OptionMatchers.Count.ShouldBe(0);

    route.PositionalMatchers[0].ShouldBeOfType<LiteralMatcher>();
    LiteralMatcher literal = (LiteralMatcher)route.PositionalMatchers[0];
    literal.Value.ShouldBe("greet");

    route.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("name");
    param.IsOptional.ShouldBeFalse();
    param.IsCatchAll.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_required_parameters()
  {
    CompiledRoute route = PatternParser.Parse("copy {source} {dest}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(3);
    route.OptionMatchers.Count.ShouldBe(0);

    ((LiteralMatcher)route.PositionalMatchers[0]).Value.ShouldBe("copy");
    ((ParameterMatcher)route.PositionalMatchers[1]).Name.ShouldBe("source");
    ((ParameterMatcher)route.PositionalMatchers[2]).Name.ShouldBe("dest");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_literals_and_parameters()
  {
    CompiledRoute route = PatternParser.Parse("deploy {env} to {region}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(4);

    ((LiteralMatcher)route.PositionalMatchers[0]).Value.ShouldBe("deploy");
    ((ParameterMatcher)route.PositionalMatchers[1]).Name.ShouldBe("env");
    ((LiteralMatcher)route.PositionalMatchers[2]).Value.ShouldBe("to");
    ((ParameterMatcher)route.PositionalMatchers[3]).Name.ShouldBe("region");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_parameter_with_description()
  {
    CompiledRoute route = PatternParser.Parse("greet {name|Person to greet}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(2);

    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("name");
    param.Description.ShouldBe("Person to greet");

    await Task.CompletedTask;
  }
}

}
