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
    CompiledRoute compiledRoute = PatternParser.Parse("build --verbose");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOptionMatcher = compiledRoute.OptionMatchers[0];
    verboseOptionMatcher.MatchPattern.ShouldBe("--verbose");
    verboseOptionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_with_required_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --config {mode}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOptionMatcher = compiledRoute.OptionMatchers[0];
    configOptionMatcher.MatchPattern.ShouldBe("--config");
    configOptionMatcher.ExpectsValue.ShouldBeTrue();
    configOptionMatcher.ParameterName.ShouldBe("mode");
    configOptionMatcher.IsOptional.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_with_optional_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --config {mode?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOptionMatcher = compiledRoute.OptionMatchers[0];
    configOptionMatcher.MatchPattern.ShouldBe("--config");
    configOptionMatcher.ExpectsValue.ShouldBeTrue();
    configOptionMatcher.ParameterName.ShouldBe("mode");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_required_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("--tag? {tag}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher tagOptionMatcher = compiledRoute.OptionMatchers[0];
    tagOptionMatcher.MatchPattern.ShouldBe("--tag");
    tagOptionMatcher.ExpectsValue.ShouldBeTrue();
    tagOptionMatcher.ParameterName.ShouldBe("tag");
    tagOptionMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_optional_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("--config? {mode?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOptionMatcher = compiledRoute.OptionMatchers[0];
    configOptionMatcher.MatchPattern.ShouldBe("--config");
    configOptionMatcher.ExpectsValue.ShouldBeTrue();
    configOptionMatcher.ParameterName.ShouldBe("mode");
    configOptionMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_short_option_flag()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build -v");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher optionMatcher = compiledRoute.OptionMatchers[0];
    optionMatcher.MatchPattern.ShouldBe("-v");
    optionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_short_option_with_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build -c {mode}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher cOptionMatcher = compiledRoute.OptionMatchers[0];
    cOptionMatcher.MatchPattern.ShouldBe("-c");
    cOptionMatcher.ExpectsValue.ShouldBeTrue();
    cOptionMatcher.ParameterName.ShouldBe("mode");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_with_alias()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --verbose,-v");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOptionMatcher = compiledRoute.OptionMatchers[0];
    verboseOptionMatcher.MatchPattern.ShouldBe("--verbose");
    verboseOptionMatcher.AlternateForm.ShouldBe("-v");
    verboseOptionMatcher.ExpectsValue.ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_option_alias_with_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --config,-c {mode}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOptionMatcher = compiledRoute.OptionMatchers[0];
    configOptionMatcher.MatchPattern.ShouldBe("--config");
    configOptionMatcher.AlternateForm.ShouldBe("-c");
    configOptionMatcher.ExpectsValue.ShouldBeTrue();
    configOptionMatcher.ParameterName.ShouldBe("mode");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("deploy --verbose --force --config {env}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(3);

    OptionMatcher verboseOptionMatcher = compiledRoute.OptionMatchers[0];
    verboseOptionMatcher.MatchPattern.ShouldBe("--verbose");
    verboseOptionMatcher.ExpectsValue.ShouldBeFalse();

    OptionMatcher forceOptionMatcher = compiledRoute.OptionMatchers[1];
    forceOptionMatcher.MatchPattern.ShouldBe("--force");
    forceOptionMatcher.ExpectsValue.ShouldBeFalse();

    OptionMatcher configOptionMatcher = compiledRoute.OptionMatchers[2];
    configOptionMatcher.MatchPattern.ShouldBe("--config");
    configOptionMatcher.ExpectsValue.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_typed_option_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("server --port {num:int}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher portOptionMatcher = compiledRoute.OptionMatchers[0];
    portOptionMatcher.MatchPattern.ShouldBe("--port");
    portOptionMatcher.ExpectsValue.ShouldBeTrue();
    portOptionMatcher.ParameterName.ShouldBe("num");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_repeated_option()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("docker --env {var}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher envOptionMatcher = compiledRoute.OptionMatchers[0];
    envOptionMatcher.MatchPattern.ShouldBe("--env");
    envOptionMatcher.ExpectsValue.ShouldBeTrue();
    envOptionMatcher.ParameterName.ShouldBe("var");
    envOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_repeated_typed_option()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("server --port {num:int}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher portOptionMatcher = compiledRoute.OptionMatchers[0];
    portOptionMatcher.MatchPattern.ShouldBe("--port");
    portOptionMatcher.ExpectsValue.ShouldBeTrue();
    portOptionMatcher.ParameterName.ShouldBe("num");
    portOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_multiple_repeated_options()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --define {key}* --exclude {pattern}*");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(2);

    OptionMatcher defineOptionMatcher = compiledRoute.OptionMatchers[0];
    defineOptionMatcher.MatchPattern.ShouldBe("--define");
    defineOptionMatcher.IsRepeated.ShouldBeTrue();

    OptionMatcher excludeOptionMatcher = compiledRoute.OptionMatchers[1];
    excludeOptionMatcher.MatchPattern.ShouldBe("--exclude");
    excludeOptionMatcher.IsRepeated.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_alias_boolean()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --verbose,-v?");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher verboseOptionMatcher = compiledRoute.OptionMatchers[0];
    verboseOptionMatcher.MatchPattern.ShouldBe("--verbose");
    verboseOptionMatcher.AlternateForm.ShouldBe("-v");
    verboseOptionMatcher.ExpectsValue.ShouldBeFalse();
    verboseOptionMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_alias_and_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("backup {source} --output,-o? {file}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher outputOptionMatcher = compiledRoute.OptionMatchers[0];
    outputOptionMatcher.MatchPattern.ShouldBe("--output");
    outputOptionMatcher.AlternateForm.ShouldBe("-o");
    outputOptionMatcher.ExpectsValue.ShouldBeTrue();
    outputOptionMatcher.ParameterName.ShouldBe("file");
    outputOptionMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_optional_flag_with_alias_and_optional_value()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("build --config,-c? {mode?}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.OptionMatchers.Count.ShouldBe(1);

    OptionMatcher configOptionMatcher = compiledRoute.OptionMatchers[0];
    configOptionMatcher.MatchPattern.ShouldBe("--config");
    configOptionMatcher.AlternateForm.ShouldBe("-c");
    configOptionMatcher.ExpectsValue.ShouldBeTrue();
    configOptionMatcher.ParameterName.ShouldBe("mode");
    configOptionMatcher.IsOptional.ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
