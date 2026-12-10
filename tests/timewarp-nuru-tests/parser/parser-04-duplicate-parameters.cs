#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser rejection of duplicate parameter names.
#endregion

#region Design
// Clear the runfile cache before parsing tests, because parsing is source-compiled and a stale cache hides parser changes.
// The same parameter name is fine in different routes.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class DuplicateParameterValidationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DuplicateParameterValidationTests>();

  public static async Task Should_reject_duplicate_positional_parameters()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("copy {source} {source}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBe(1);
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError duplicateParameterNamesError = (DuplicateParameterNamesError)patternException.SemanticErrors[0];
    duplicateParameterNamesError.ParameterName.ShouldBe("source");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_parameters_with_different_types()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("range {value:int} {value:double}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError duplicateParameterNamesError = (DuplicateParameterNamesError)patternException.SemanticErrors[0];
    duplicateParameterNamesError.ParameterName.ShouldBe("value");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_option_parameters()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --config {cfg} --mode {cfg}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError duplicateParameterNamesError = (DuplicateParameterNamesError)patternException.SemanticErrors[0];
    duplicateParameterNamesError.ParameterName.ShouldBe("cfg");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_across_positional_and_option()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env} --config {env}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError duplicateParameterNamesError = (DuplicateParameterNamesError)patternException.SemanticErrors[0];
    duplicateParameterNamesError.ParameterName.ShouldBe("env");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_same_name_in_different_routes()
  {
    CompiledRoute route1CompiledRoute = PatternParser.Parse("copy {source} {dest}");
    CompiledRoute route2CompiledRoute = PatternParser.Parse("move {source} {dest}");

    route1CompiledRoute.ShouldNotBeNull();
    route2CompiledRoute.ShouldNotBeNull();

    ParameterMatcher route1ParameterMatcher = (ParameterMatcher)route1CompiledRoute.PositionalMatchers[1];
    ParameterMatcher route2ParameterMatcher = (ParameterMatcher)route2CompiledRoute.PositionalMatchers[1];

    route1ParameterMatcher.Name.ShouldBe("source");
    route2ParameterMatcher.Name.ShouldBe("source");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_with_optional_modifier()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env} {env?}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError duplicateParameterNamesError = (DuplicateParameterNamesError)patternException.SemanticErrors[0];
    duplicateParameterNamesError.ParameterName.ShouldBe("env");

    await Task.CompletedTask;
  }
}

}
