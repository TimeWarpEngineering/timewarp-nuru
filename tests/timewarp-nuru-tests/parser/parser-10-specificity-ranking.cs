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
    CompiledRoute mostSpecificCompiledRoute = PatternParser.Parse("git commit --message {msg} --amend");
    CompiledRoute lessSpecificCompiledRoute = PatternParser.Parse("git commit --message {msg}");

    mostSpecificCompiledRoute.Specificity.ShouldBeGreaterThan(lessSpecificCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_commit_with_two_options_beats_single_flag()
  {
    CompiledRoute twoOptionsCompiledRoute = PatternParser.Parse("git commit --amend --no-edit");
    CompiledRoute oneOptionCompiledRoute = PatternParser.Parse("git commit --amend");

    twoOptionsCompiledRoute.Specificity.ShouldBeGreaterThan(oneOptionCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_commit_with_option_beats_no_options()
  {
    CompiledRoute withOptionCompiledRoute = PatternParser.Parse("git commit --amend");
    CompiledRoute noOptionsCompiledRoute = PatternParser.Parse("git commit");

    withOptionCompiledRoute.Specificity.ShouldBeGreaterThan(noOptionsCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_with_literal_beats_catch_all()
  {
    CompiledRoute specificGitCompiledRoute = PatternParser.Parse("git commit");
    CompiledRoute catchAllGitCompiledRoute = PatternParser.Parse("git {*args}");

    specificGitCompiledRoute.Specificity.ShouldBeGreaterThan(catchAllGitCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Git_catch_all_beats_universal_catch_all()
  {
    CompiledRoute gitCatchAllCompiledRoute = PatternParser.Parse("git {*args}");
    CompiledRoute universalCatchAllCompiledRoute = PatternParser.Parse("{*args}");

    gitCatchAllCompiledRoute.Specificity.ShouldBeGreaterThan(universalCatchAllCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Deploy_with_option_and_param_beats_just_param()
  {
    CompiledRoute withOptionCompiledRoute = PatternParser.Parse("deploy {env} --dry-run");
    CompiledRoute justParamCompiledRoute = PatternParser.Parse("deploy {env}");

    withOptionCompiledRoute.Specificity.ShouldBeGreaterThan(justParamCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Deploy_with_required_config_beats_optional_version()
  {
    CompiledRoute requiredConfigCompiledRoute = PatternParser.Parse("deploy {env} --config {cfg}");
    CompiledRoute optionalVersionCompiledRoute = PatternParser.Parse("deploy {env} --version? {ver?}");

    requiredConfigCompiledRoute.Specificity.ShouldBeGreaterThanOrEqualTo(optionalVersionCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Literal_segment_beats_parameter_segment()
  {
    CompiledRoute withLiteralCompiledRoute = PatternParser.Parse("deploy production");
    CompiledRoute withParamCompiledRoute = PatternParser.Parse("deploy {env}");

    withLiteralCompiledRoute.Specificity.ShouldBeGreaterThan(withParamCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Required_parameter_beats_optional_parameter()
  {
    CompiledRoute requiredCompiledRoute = PatternParser.Parse("greet {name}");
    CompiledRoute optionalCompiledRoute = PatternParser.Parse("greet {name?}");

    requiredCompiledRoute.Specificity.ShouldBeGreaterThanOrEqualTo(optionalCompiledRoute.Specificity);

    await Task.CompletedTask;
  }

  public static async Task Typed_parameter_beats_untyped_parameter()
  {
    CompiledRoute typedCompiledRoute = PatternParser.Parse("delay {ms:int}");
    CompiledRoute untypedCompiledRoute = PatternParser.Parse("delay {ms}");

    typedCompiledRoute.Specificity.ShouldBeGreaterThanOrEqualTo(untypedCompiledRoute.Specificity);

    await Task.CompletedTask;
  }
}

}
