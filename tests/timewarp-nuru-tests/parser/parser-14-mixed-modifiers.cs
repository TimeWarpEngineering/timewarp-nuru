#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of parameters and options with mixed modifiers.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// Covers combining optional (?) and repeated (*) modifiers on options and parameters.
// The correct order is {key?}* not {key}*?, and modifiers belong on the parameter, not on the flag name.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class MixedModifiersTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MixedModifiersTests>();

  public static async Task Should_parse_optional_flag_with_repeated_param()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("docker --env? {var}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher envOptionMatcher = compiledRoute.OptionMatchers[0];
    envOptionMatcher.MatchPattern.ShouldBe("--env");
    envOptionMatcher.IsOptional.ShouldBeTrue();
    envOptionMatcher.ExpectsValue.ShouldBeTrue();
    envOptionMatcher.ParameterName.ShouldBe("var");
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_optional_repeated_param()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("deploy --env? {var?}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher envOptionMatcher = compiledRoute.OptionMatchers[0];
    envOptionMatcher.MatchPattern.ShouldBe("--env");
    envOptionMatcher.IsOptional.ShouldBeTrue();
    envOptionMatcher.ExpectsValue.ShouldBeTrue();
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_repeated_typed_param()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run --port? {p:int}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher portOptionMatcher = compiledRoute.OptionMatchers[0];
    portOptionMatcher.MatchPattern.ShouldBe("--port");
    portOptionMatcher.IsOptional.ShouldBeTrue();
    portOptionMatcher.IsRepeated.ShouldBeTrue();
    portOptionMatcher.ParameterName.ShouldBe("p");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_optional_repeated_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("deploy --label? {l}* --env? {e}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(2);

    OptionMatcher labelOptionMatcher = compiledRoute.OptionMatchers[0];
    labelOptionMatcher.MatchPattern.ShouldBe("--label");
    labelOptionMatcher.IsOptional.ShouldBeTrue();
    labelOptionMatcher.IsRepeated.ShouldBeTrue();

    OptionMatcher envOptionMatcher = compiledRoute.OptionMatchers[1];
    envOptionMatcher.MatchPattern.ShouldBe("--env");
    envOptionMatcher.IsOptional.ShouldBeTrue();
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_real_world_docker_pattern()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("docker run {img} --env? {e}* --volume? {v}* --detach?");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(3);

    ParameterMatcher? imgParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "img");
    imgParameterMatcher.ShouldNotBeNull();

    OptionMatcher? envOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--env");
    envOptionMatcher.ShouldNotBeNull();
    envOptionMatcher.IsOptional.ShouldBeTrue();
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    OptionMatcher? volumeOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--volume");
    volumeOptionMatcher.ShouldNotBeNull();
    volumeOptionMatcher.IsOptional.ShouldBeTrue();
    volumeOptionMatcher.IsRepeated.ShouldBeTrue();

    OptionMatcher? detachOptionMatcher = compiledRoute.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--detach");
    detachOptionMatcher.ShouldNotBeNull();
    detachOptionMatcher.IsOptional.ShouldBeTrue();
    detachOptionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_modifiers_with_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("exec {cmd} --env? {e}* {*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.CatchAllParameterName.ShouldBe("args");

    ParameterMatcher? cmdParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "cmd");
    cmdParameterMatcher.ShouldNotBeNull();
    cmdParameterMatcher.IsCatchAll.ShouldBeFalse();

    OptionMatcher envOptionMatcher = compiledRoute.OptionMatchers[0];
    envOptionMatcher.MatchPattern.ShouldBe("--env");
    envOptionMatcher.IsOptional.ShouldBeTrue();
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_repeated_with_required_and_optional_positionals()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("cmd {pos1} {pos2?} --opt? {val}*");

    compiledRoute.ShouldNotBeNull();

    ParameterMatcher? pos1ParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "pos1");
    pos1ParameterMatcher.ShouldNotBeNull();
    pos1ParameterMatcher.IsOptional.ShouldBeFalse();

    ParameterMatcher? pos2ParameterMatcher = compiledRoute.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "pos2");
    pos2ParameterMatcher.ShouldNotBeNull();
    pos2ParameterMatcher.IsOptional.ShouldBeTrue();

    OptionMatcher optionMatcher = compiledRoute.OptionMatchers[0];
    optionMatcher.MatchPattern.ShouldBe("--opt");
    optionMatcher.IsOptional.ShouldBeTrue();
    optionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_parameter()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --define {key}*?")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_flag()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("docker --env*?")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_modifiers_on_flag_not_param()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("test --tag?* {t}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }
}

}
