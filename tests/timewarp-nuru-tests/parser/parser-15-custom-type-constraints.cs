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
    CompiledRoute compiledRoute = PatternParser.Parse("process {file:fileinfo}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(2);
    compiledRoute.OptionMatchers.Count.ShouldBe(0);

    compiledRoute.PositionalMatchers[1].ShouldBeOfType<ParameterMatcher>();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("file");
    parameterMatcher.Constraint.ShouldBe("fileinfo");
    parameterMatcher.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_pascalcase()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("load {data:MyCustomType}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("data");
    parameterMatcher.Constraint.ShouldBe("MyCustomType");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_with_underscores()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("parse {input:my_custom_type}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("input");
    parameterMatcher.Constraint.ShouldBe("my_custom_type");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_starting_with_underscore()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("handle {value:_internal}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("value");
    parameterMatcher.Constraint.ShouldBe("_internal");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_constraint_with_numbers()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("connect {addr:ipv4address}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("addr");
    parameterMatcher.Constraint.ShouldBe("ipv4address");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_custom_type_starting_with_number()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("invalid {x:123type}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);
    patternException.ParseErrors[0].ToString().ShouldContain("123type");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_custom_type_with_special_characters()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("invalid {x:my-type}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_custom_type_constraints()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("copy {source:fileinfo} {dest:directoryinfo}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(3);

    ParameterMatcher sourceParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    sourceParameterMatcher.Name.ShouldBe("source");
    sourceParameterMatcher.Constraint.ShouldBe("fileinfo");

    ParameterMatcher destParameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[2];
    destParameterMatcher.Name.ShouldBe("dest");
    destParameterMatcher.Constraint.ShouldBe("directoryinfo");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_custom_type_with_optional_modifier()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("load {config:fileinfo?}");

    compiledRoute.ShouldNotBeNull();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("config");
    parameterMatcher.Constraint.ShouldBe("fileinfo?");
    parameterMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

}

}
