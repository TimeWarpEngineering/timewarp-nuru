#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser diagnostics for route pattern syntax errors.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// Covers edge cases in lexical and syntactic validation.
// Identifiers must start with a letter or underscore, not a digit.
// Only one modifier is allowed per parameter: {*param} or {param?}, not both.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class SyntaxErrorTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SyntaxErrorTests>();

  public static async Task Should_reject_identifier_starting_with_number()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build {123abc}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_incomplete_parameter_with_only_opening_brace()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("run {")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_empty_parameter_braces()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("test { }")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_incomplete_option_parameter()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --config {")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_unexpected_closing_brace()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("test }")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }

  public static async Task Should_reject_combined_catchall_and_optional_modifiers()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {*files?}")
    );

    exception.ParseErrors.ShouldNotBeNull();
    exception.ParseErrors.Count.ShouldBeGreaterThan(0);

    await Task.CompletedTask;
  }
}

}
