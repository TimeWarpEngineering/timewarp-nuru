#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of custom type constraints, after the parser fix for issue 62.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class CustomTypeConstraintParsingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CustomTypeConstraintParsingTests>();

  public static async Task Should_parse_custom_type_constraint_lowercase()
  {
    CompiledRoute route = PatternParser.Parse("process {file:fileinfo}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(2);
    route.OptionMatchers.Count.ShouldBe(0);

    route.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("file");
    param.Constraint.ShouldBe("fileinfo");
    param.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_pascalcase()
  {
    CompiledRoute route = PatternParser.Parse("load {data:MyCustomType}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("data");
    param.Constraint.ShouldBe("MyCustomType");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_with_underscores()
  {
    CompiledRoute route = PatternParser.Parse("parse {input:my_custom_type}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("input");
    param.Constraint.ShouldBe("my_custom_type");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_starting_with_underscore()
  {
    CompiledRoute route = PatternParser.Parse("handle {value:_internal}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("value");
    param.Constraint.ShouldBe("_internal");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_with_numbers()
  {
    CompiledRoute route = PatternParser.Parse("connect {addr:ipv4address}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("addr");
    param.Constraint.ShouldBe("ipv4address");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_custom_type_starting_with_number()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("invalid {x:123type}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);
    exception.ParseErrors[0].ToString().ShouldContain("123type");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_custom_type_with_special_characters()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("invalid {x:my-type}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_custom_type_constraints()
  {
    CompiledRoute route = PatternParser.Parse("copy {source:fileinfo} {dest:directoryinfo}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher sourceParam = (ParameterMatcher)route.PositionalMatchers[1];
    sourceParam.Name.ShouldBe("source");
    sourceParam.Constraint.ShouldBe("fileinfo");

    ParameterMatcher destParam = (ParameterMatcher)route.PositionalMatchers[2];
    destParam.Name.ShouldBe("dest");
    destParam.Constraint.ShouldBe("directoryinfo");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_with_optional_modifier()
  {
    CompiledRoute route = PatternParser.Parse("load {config:fileinfo?}");

    route.ShouldNotBeNull();
    ParameterMatcher param = (ParameterMatcher)route.PositionalMatchers[1];
    param.Name.ShouldBe("config");
    param.Constraint.ShouldBe("fileinfo?");
    param.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

}

}
