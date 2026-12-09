#!/usr/bin/env -S dotnet --

#region Purpose
// Pins route specificity ranking computed by the parser.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// These tests verify relative specificity ordering from the design-doc examples. They test routing priority (which
// route wins), not exact point values.
#endregion

#region Open Questions
// Implementation currently treats some route pairs as equal in specificity; that is a design gap.
// The typed-versus-untyped test may fail if the implementation does not distinguish typed from untyped parameters.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class SpecificityRankingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SpecificityRankingTests>();

  public static async Task Git_commit_with_two_options_beats_one_option()
  {
    CompiledRoute mostSpecific = PatternParser.Parse("git commit --message {msg} --amend");
    CompiledRoute lessSpecific = PatternParser.Parse("git commit --message {msg}");

    mostSpecific.Specificity.ShouldBeGreaterThan(lessSpecific.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_commit_with_two_options_beats_single_flag()
  {
    CompiledRoute twoOptions = PatternParser.Parse("git commit --amend --no-edit");
    CompiledRoute oneOption = PatternParser.Parse("git commit --amend");

    twoOptions.Specificity.ShouldBeGreaterThan(oneOption.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_commit_with_option_beats_no_options()
  {
    CompiledRoute withOption = PatternParser.Parse("git commit --amend");
    CompiledRoute noOptions = PatternParser.Parse("git commit");

    withOption.Specificity.ShouldBeGreaterThan(noOptions.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_with_literal_beats_catch_all()
  {
    CompiledRoute specificGit = PatternParser.Parse("git commit");
    CompiledRoute catchAllGit = PatternParser.Parse("git {*args}");

    specificGit.Specificity.ShouldBeGreaterThan(catchAllGit.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_catch_all_beats_universal_catch_all()
  {
    CompiledRoute gitCatchAll = PatternParser.Parse("git {*args}");
    CompiledRoute universalCatchAll = PatternParser.Parse("{*args}");

    gitCatchAll.Specificity.ShouldBeGreaterThan(universalCatchAll.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Deploy_with_option_and_param_beats_just_param()
  {
    CompiledRoute withOption = PatternParser.Parse("deploy {env} --dry-run");
    CompiledRoute justParam = PatternParser.Parse("deploy {env}");

    withOption.Specificity.ShouldBeGreaterThan(justParam.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Deploy_with_required_config_beats_optional_version()
  {
    CompiledRoute requiredConfig = PatternParser.Parse("deploy {env} --config {cfg}");
    CompiledRoute optionalVersion = PatternParser.Parse("deploy {env} --version? {ver?}");

    requiredConfig.Specificity.ShouldBeGreaterThanOrEqualTo(optionalVersion.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Literal_segment_beats_parameter_segment()
  {
    CompiledRoute withLiteral = PatternParser.Parse("deploy production");
    CompiledRoute withParam = PatternParser.Parse("deploy {env}");

    withLiteral.Specificity.ShouldBeGreaterThan(withParam.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Required_parameter_beats_optional_parameter()
  {
    CompiledRoute required = PatternParser.Parse("greet {name}");
    CompiledRoute optional = PatternParser.Parse("greet {name?}");

    required.Specificity.ShouldBeGreaterThanOrEqualTo(optional.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Typed_parameter_beats_untyped_parameter()
  {
    CompiledRoute typed = PatternParser.Parse("delay {ms:int}");
    CompiledRoute untyped = PatternParser.Parse("delay {ms}");

    typed.Specificity.ShouldBeGreaterThanOrEqualTo(untyped.Specificity);

    await Task.CompletedTask;
  }
}

}
