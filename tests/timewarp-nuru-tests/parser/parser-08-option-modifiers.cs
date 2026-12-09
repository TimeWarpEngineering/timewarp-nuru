#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parsing of option modifiers.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// Options are flags (--verbose, -v) that can optionally take parameters.
// Pattern `--flag? {value}`: the flag is optional but its value is required when the flag is present.
// Pattern `--flag? {value?}`: both are optional. IsOptional on the option refers to whether the option itself can be
// omitted; parameter optionality (the ? in {mode?}) is handled during binding, not stored on OptionMatcher, and the
// router checks handler parameter nullability. Type information is likewise resolved during binding.
// Pattern `--verbose,-v?`: the ? after an alias applies to both forms.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class OptionModifiersTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionModifiersTests>();

  public static async Task Should_parse_boolean_flag()
  {
    CompiledRoute route = PatternParser.Parse("build --verbose");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOption = route.OptionMatchers[0];
    verboseOption.MatchPattern.ShouldBe("--verbose");
    verboseOption.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_with_required_value()
  {
    CompiledRoute route = PatternParser.Parse("build --config {mode}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOption = route.OptionMatchers[0];
    configOption.MatchPattern.ShouldBe("--config");
    configOption.ExpectsValue.ShouldBeTrue();
    configOption.ParameterName.ShouldBe("mode");
    configOption.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_with_optional_value()
  {
    CompiledRoute route = PatternParser.Parse("build --config {mode?}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOption = route.OptionMatchers[0];
    configOption.MatchPattern.ShouldBe("--config");
    configOption.ExpectsValue.ShouldBeTrue();
    configOption.ParameterName.ShouldBe("mode");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_required_value()
  {
    CompiledRoute route = PatternParser.Parse("--tag? {tag}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher tagOption = route.OptionMatchers[0];
    tagOption.MatchPattern.ShouldBe("--tag");
    tagOption.ExpectsValue.ShouldBeTrue();
    tagOption.ParameterName.ShouldBe("tag");
    tagOption.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_optional_value()
  {
    CompiledRoute route = PatternParser.Parse("--config? {mode?}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOption = route.OptionMatchers[0];
    configOption.MatchPattern.ShouldBe("--config");
    configOption.ExpectsValue.ShouldBeTrue();
    configOption.ParameterName.ShouldBe("mode");
    configOption.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_short_option_flag()
  {
    CompiledRoute route = PatternParser.Parse("build -v");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher vOption = route.OptionMatchers[0];
    vOption.MatchPattern.ShouldBe("-v");
    vOption.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_short_option_with_value()
  {
    CompiledRoute route = PatternParser.Parse("build -c {mode}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher cOption = route.OptionMatchers[0];
    cOption.MatchPattern.ShouldBe("-c");
    cOption.ExpectsValue.ShouldBeTrue();
    cOption.ParameterName.ShouldBe("mode");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_with_alias()
  {
    CompiledRoute route = PatternParser.Parse("build --verbose,-v");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOption = route.OptionMatchers[0];
    verboseOption.MatchPattern.ShouldBe("--verbose");
    verboseOption.AlternateForm.ShouldBe("-v");
    verboseOption.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_alias_with_value()
  {
    CompiledRoute route = PatternParser.Parse("build --config,-c {mode}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOption = route.OptionMatchers[0];
    configOption.MatchPattern.ShouldBe("--config");
    configOption.AlternateForm.ShouldBe("-c");
    configOption.ExpectsValue.ShouldBeTrue();
    configOption.ParameterName.ShouldBe("mode");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_options()
  {
    CompiledRoute route = PatternParser.Parse("deploy --verbose --force --config {env}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher verboseOption = route.OptionMatchers[0];
    verboseOption.MatchPattern.ShouldBe("--verbose");
    verboseOption.ExpectsValue.ShouldBeFalse();

    OptionMatcher forceOption = route.OptionMatchers[1];
    forceOption.MatchPattern.ShouldBe("--force");
    forceOption.ExpectsValue.ShouldBeFalse();

    OptionMatcher configOption = route.OptionMatchers[2];
    configOption.MatchPattern.ShouldBe("--config");
    configOption.ExpectsValue.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_typed_option_value()
  {
    CompiledRoute route = PatternParser.Parse("server --port {num:int}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher portOption = route.OptionMatchers[0];
    portOption.MatchPattern.ShouldBe("--port");
    portOption.ExpectsValue.ShouldBeTrue();
    portOption.ParameterName.ShouldBe("num");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_repeated_option()
  {
    CompiledRoute route = PatternParser.Parse("docker --env {var}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher envOption = route.OptionMatchers[0];
    envOption.MatchPattern.ShouldBe("--env");
    envOption.ExpectsValue.ShouldBeTrue();
    envOption.ParameterName.ShouldBe("var");
    envOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_repeated_typed_option()
  {
    CompiledRoute route = PatternParser.Parse("server --port {num:int}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher portOption = route.OptionMatchers[0];
    portOption.MatchPattern.ShouldBe("--port");
    portOption.ExpectsValue.ShouldBeTrue();
    portOption.ParameterName.ShouldBe("num");
    portOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_repeated_options()
  {
    CompiledRoute route = PatternParser.Parse("build --define {key}* --exclude {pattern}*");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(2);

    OptionMatcher defineOption = route.OptionMatchers[0];
    defineOption.MatchPattern.ShouldBe("--define");
    defineOption.IsRepeated.ShouldBeTrue();

    OptionMatcher excludeOption = route.OptionMatchers[1];
    excludeOption.MatchPattern.ShouldBe("--exclude");
    excludeOption.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_alias_boolean()
  {
    CompiledRoute route = PatternParser.Parse("build --verbose,-v?");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOption = route.OptionMatchers[0];
    verboseOption.MatchPattern.ShouldBe("--verbose");
    verboseOption.AlternateForm.ShouldBe("-v");
    verboseOption.ExpectsValue.ShouldBeFalse();
    verboseOption.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_alias_and_value()
  {
    CompiledRoute route = PatternParser.Parse("backup {source} --output,-o? {file}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher outputOption = route.OptionMatchers[0];
    outputOption.MatchPattern.ShouldBe("--output");
    outputOption.AlternateForm.ShouldBe("-o");
    outputOption.ExpectsValue.ShouldBeTrue();
    outputOption.ParameterName.ShouldBe("file");
    outputOption.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_alias_and_optional_value()
  {
    CompiledRoute route = PatternParser.Parse("build --config,-c? {mode?}");

    route.ShouldNotBeNull();
    route.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOption = route.OptionMatchers[0];
    configOption.MatchPattern.ShouldBe("--config");
    configOption.AlternateForm.ShouldBe("-c");
    configOption.ExpectsValue.ShouldBeTrue();
    configOption.ParameterName.ShouldBe("mode");
    configOption.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
