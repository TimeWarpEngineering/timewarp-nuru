#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser error reporting for invalid route patterns.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// Verifies error coverage for both semantic errors (NURU_S###, already tested in earlier files and checked here for
// coverage) and parse errors (NURU_P###), plus modifier-syntax errors and edge cases.
// An empty pattern is valid and matches no arguments; a whitespace-only pattern is treated as empty after normalization.
// The array modifier must come before the optional modifier ({env*?} not {env?*}); both orders of ?* and *? are likely
// invalid.
#endregion

#region Open Questions
// Specificity assertions for the edge-case patterns wait until the specificity constants are extracted.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class ErrorReportingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ErrorReportingTests>();

  public static async Task Should_report_duplicate_parameter_names()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {arg} {arg}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_conflicting_optional_parameters()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {arg1?} {arg2?}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_catchall_not_last()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*args} {script}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_mixed_catchall_with_optional()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script?} {*args}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_optional_before_required()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {arg?} {script}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<OptionalBeforeRequiredError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_invalid_end_of_options()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run --")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_report_options_after_end_of_options()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run -- {*args} --verbose")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_parameter_syntax()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("prompt <input>")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_unbalanced_braces()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_option_format()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build ---config")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_double_question_mark_on_flag()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--flag??")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_double_asterisk_on_option_value()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env {var}**")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_before_option()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("?--flag")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_inside_option_name()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--?flag")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_asterisk_before_option()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("*--env {var}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_asterisk_on_flag_name()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env* {var}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_in_short_option()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("-?v")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_flag()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--flag*?")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_option_value()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env {var}*?")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_in_parameter()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env?*}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_before_parameter_name()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build {?target}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_asterisk_with_question_mark_before_name()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*?args}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_in_option_value()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env? {*var}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_inside_parameter()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--flag {?param}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_modifier_after_closing_brace()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("test {param}? --flag")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_accept_empty_pattern()
  {
    CompiledRoute route = PatternParser.Parse("");

    route.ShouldNotBeNull();
    route.Specificity.ShouldBe(0);
    route.PositionalMatchers.Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_normalize_whitespace_only_pattern()
  {
    CompiledRoute route = PatternParser.Parse("   ");

    route.ShouldNotBeNull();
    route.Specificity.ShouldBe(0);
    route.PositionalMatchers.Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_literal()
  {
    CompiledRoute route = PatternParser.Parse("run");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_parameter()
  {
    CompiledRoute route = PatternParser.Parse("{cmd}");

    route.ShouldNotBeNull();
    route.PositionalMatchers.Count.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_catchall()
  {
    CompiledRoute route = PatternParser.Parse("{*args}");

    route.ShouldNotBeNull();
    route.HasCatchAll.ShouldBeTrue();
    route.PositionalMatchers.Count.ShouldBe(1);

    await Task.CompletedTask;
  }
}

}
