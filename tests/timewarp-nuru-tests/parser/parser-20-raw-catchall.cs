#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the raw catch-all marker {**args}: it parses as a catch-all that is also raw,
// and it cannot share the route with other parameters, options, '--', or a type constraint.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class RawCatchAllTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RawCatchAllTests>();

  public static async Task Should_parse_raw_catchall_as_catch_all_and_raw()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("{**args}");

    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");
    compiledRoute.IsRawCatchAll.ShouldBeTrue();
    compiledRoute.Specificity.ShouldBe(PatternParser.Parse("{*args}").Specificity);

    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[0];
    parameterMatcher.IsCatchAll.ShouldBeTrue();
    parameterMatcher.IsRaw.ShouldBeTrue();
    parameterMatcher.ToDisplayString().ShouldBe("{**args}");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_raw_catchall_after_literals_with_description()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("tail {**args|the rest}");

    compiledRoute.PositionalMatchers.Count.ShouldBe(2);
    LiteralMatcher literalMatcher = (LiteralMatcher)compiledRoute.PositionalMatchers[0];
    literalMatcher.Value.ShouldBe("tail");

    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.Name.ShouldBe("args");
    parameterMatcher.IsRaw.ShouldBeTrue();
    parameterMatcher.Description.ShouldBe("the rest");
    parameterMatcher.Constraint.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_leave_star_catchall_not_raw()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("exec {*args}");

    compiledRoute.IsRawCatchAll.ShouldBeFalse();
    ParameterMatcher parameterMatcher = (ParameterMatcher)compiledRoute.PositionalMatchers[1];
    parameterMatcher.IsCatchAll.ShouldBeTrue();
    parameterMatcher.IsRaw.ShouldBeFalse();
    parameterMatcher.ToDisplayString().ShouldBe("{*args}");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_raw_catchall_with_another_parameter()
  {
    await AssertRawNotAlone("cmd {file} {**args}");
  }

  public static async Task Should_reject_raw_catchall_with_an_option()
  {
    await AssertRawNotAlone("cmd {**args} --verbose");
  }

  public static async Task Should_reject_raw_catchall_after_end_of_options()
  {
    await AssertRawNotAlone("cmd -- {**args}");
  }

  public static async Task Should_reject_raw_catchall_with_a_type_constraint()
  {
    await AssertRawNotAlone("{**args:int}");
    await AssertRawNotAlone("{**args:string}");
  }

  public static async Task Should_reject_optional_raw_catchall_as_a_modifier()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("{**args?}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors!.ShouldContain(parseError => parseError is InvalidModifierCombinationError);

    await Task.CompletedTask;
  }

  private static Task AssertRawNotAlone(string pattern)
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse(pattern)
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors!.ShouldContain(semanticError => semanticError is RawCatchAllNotAloneError);
    return Task.CompletedTask;
  }
}
}
