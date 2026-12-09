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
    CompiledRoute route = PatternParser.Parse("docker --env? {var}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher envOption = route.OptionMatchers[0];
    envOption.MatchPattern.ShouldBe("--env");
    envOption.IsOptional.ShouldBeTrue();
    envOption.ExpectsValue.ShouldBeTrue();
    envOption.ParameterName.ShouldBe("var");
    envOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_optional_repeated_param()
  {
    CompiledRoute route = PatternParser.Parse("deploy --env? {var?}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher envOption = route.OptionMatchers[0];
    envOption.MatchPattern.ShouldBe("--env");
    envOption.IsOptional.ShouldBeTrue();
    envOption.ExpectsValue.ShouldBeTrue();
    envOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_repeated_typed_param()
  {
    CompiledRoute route = PatternParser.Parse("run --port? {p:int}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher portOption = route.OptionMatchers[0];
    portOption.MatchPattern.ShouldBe("--port");
    portOption.IsOptional.ShouldBeTrue();
    portOption.IsRepeated.ShouldBeTrue();
    portOption.ParameterName.ShouldBe("p");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_optional_repeated_options()
  {
    CompiledRoute route = PatternParser.Parse("deploy --label? {l}* --env? {e}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(2);

    OptionMatcher labelOption = route.OptionMatchers[0];
    labelOption.MatchPattern.ShouldBe("--label");
    labelOption.IsOptional.ShouldBeTrue();
    labelOption.IsRepeated.ShouldBeTrue();

    OptionMatcher envOption = route.OptionMatchers[1];
    envOption.MatchPattern.ShouldBe("--env");
    envOption.IsOptional.ShouldBeTrue();
    envOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_real_world_docker_pattern()
  {
    CompiledRoute route = PatternParser.Parse("docker run {img} --env? {e}* --volume? {v}* --detach?");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(3);

    ParameterMatcher? imgParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "img");
    imgParam.ShouldNotBeNull();

    OptionMatcher? envOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--env");
    envOption.ShouldNotBeNull();
    envOption.IsOptional.ShouldBeTrue();
    envOption.IsRepeated.ShouldBeTrue();

    OptionMatcher? volumeOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--volume");
    volumeOption.ShouldNotBeNull();
    volumeOption.IsOptional.ShouldBeTrue();
    volumeOption.IsRepeated.ShouldBeTrue();

    OptionMatcher? detachOption = route.OptionMatchers.FirstOrDefault(o => o.MatchPattern == "--detach");
    detachOption.ShouldNotBeNull();
    detachOption.IsOptional.ShouldBeTrue();
    detachOption.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_modifiers_with_catchall()
  {
    CompiledRoute route = PatternParser.Parse("exec {cmd} --env? {e}* {*args}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.CatchAllParameterName.ShouldBe("args");

    ParameterMatcher? cmdParam = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "cmd");
    cmdParam.ShouldNotBeNull();
    cmdParam.IsCatchAll.ShouldBeFalse();

    OptionMatcher envOption = route.OptionMatchers[0];
    envOption.MatchPattern.ShouldBe("--env");
    envOption.IsOptional.ShouldBeTrue();
    envOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_repeated_with_required_and_optional_positionals()
  {
    CompiledRoute route = PatternParser.Parse("cmd {pos1} {pos2?} --opt? {val}*");

    route.ShouldNotBeNull();

    ParameterMatcher? pos1 = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "pos1");
    pos1.ShouldNotBeNull();
    pos1.IsOptional.ShouldBeFalse();

    ParameterMatcher? pos2 = route.PositionalMatchers.OfType<ParameterMatcher>()
      .FirstOrDefault(p => p.Name == "pos2");
    pos2.ShouldNotBeNull();
    pos2.IsOptional.ShouldBeTrue();

    OptionMatcher optOption = route.OptionMatchers[0];
    optOption.MatchPattern.ShouldBe("--opt");
    optOption.IsOptional.ShouldBeTrue();
    optOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_parameter()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --define {key}*?")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_flag()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("docker --env*?")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_modifiers_on_flag_not_param()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("test --tag?* {t}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }
}

}
