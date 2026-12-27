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
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {arg} {arg}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_conflicting_optional_parameters()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {arg1?} {arg2?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<ConflictingOptionalParametersError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_catchall_not_last()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*args} {script}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<CatchAllNotAtEndError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_mixed_catchall_with_optional()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {script?} {*args}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<MixedCatchAllWithOptionalError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_optional_before_required()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {arg?} {script}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<OptionalBeforeRequiredError>();

    await Task.CompletedTask;
  }

  public static async Task Should_report_invalid_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run --")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_report_options_after_end_of_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run -- {*args} --verbose")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_parameter_syntax()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("prompt <input>")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_unbalanced_braces()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Single().ShouldBe(new UnbalancedBracesError(7, 4, "deploy {env"));

    await Task.CompletedTask;
  }

  public static async Task Should_report_unexpected_token_inside_balanced_braces()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("greet {first name}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors[0].ShouldBe(new UnexpectedTokenError(13, 4, "name", "Expected '}'"));
    patternException.ParseErrors.ShouldNotContain(parseError => parseError is UnbalancedBracesError);

    await Task.CompletedTask;
  }

  public static async Task Should_report_missing_brace_before_another_segment()
  {
    foreach (string pattern in new[] { "deploy {env {tag}", "deploy {env --force" })
    {
      PatternException patternException = Should.Throw<PatternException>(() => PatternParser.Parse(pattern));

      patternException.ParseErrors.ShouldNotBeNull();
      patternException.ParseErrors[0].ShouldBe(new UnbalancedBracesError(7, 4, pattern));
    }

    await Task.CompletedTask;
  }

  public static async Task Should_reject_invalid_option_format()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build ---config")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_double_question_mark_on_flag()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--flag??")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_double_asterisk_on_option_value()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env {var}**")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_before_option()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("?--flag")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_inside_option_name()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--?flag")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_asterisk_before_option()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("*--env {var}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_asterisk_on_flag_name()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env* {var}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_in_short_option()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("-?v")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_flag()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--flag*?")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_on_option_value()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env {var}*?")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_wrong_modifier_order_in_parameter()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env?*}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_before_parameter_name()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build {?target}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_asterisk_with_question_mark_before_name()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {*?args}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_catchall_in_option_value()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--env? {*var}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_question_mark_inside_parameter()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("--flag {?param}")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_modifier_after_closing_brace()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("test {param}? --flag")
    );

    patternException.ParseErrors.ShouldNotBeNull();
    patternException.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_accept_empty_pattern()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.Specificity.ShouldBe(0);
    compiledRoute.PositionalMatchers.Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_normalize_whitespace_only_pattern()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("   ");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.Specificity.ShouldBe(0);
    compiledRoute.PositionalMatchers.Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_literal()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("run");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_parameter()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("{cmd}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.PositionalMatchers.Count.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_single_catchall()
  {
    CompiledRoute compiledRoute = PatternParser.Parse("{*args}");

    compiledRoute.ShouldNotBeNull();
    compiledRoute.HasCatchAll.ShouldBeTrue();
    compiledRoute.PositionalMatchers.Count.ShouldBe(1);

    await Task.CompletedTask;
  }
}

}
