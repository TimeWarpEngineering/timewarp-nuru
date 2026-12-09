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
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("copy {source} {source}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors.Count.ShouldBe(1);
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError error = (DuplicateParameterNamesError)exception.SemanticErrors[0];
    error.ParameterName.ShouldBe("source");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_parameters_with_different_types()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("range {value:int} {value:double}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError error = (DuplicateParameterNamesError)exception.SemanticErrors[0];
    error.ParameterName.ShouldBe("value");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_option_parameters()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --config {cfg} --mode {cfg}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError error = (DuplicateParameterNamesError)exception.SemanticErrors[0];
    error.ParameterName.ShouldBe("cfg");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_across_positional_and_option()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env} --config {env}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError error = (DuplicateParameterNamesError)exception.SemanticErrors[0];
    error.ParameterName.ShouldBe("env");

    await Task.CompletedTask;
  }

  public static async Task Should_allow_same_name_in_different_routes()
  {
    CompiledRoute route1 = PatternParser.Parse("copy {source} {dest}");
    CompiledRoute route2 = PatternParser.Parse("move {source} {dest}");

    route1.ShouldNotBeNull();
    route2.ShouldNotBeNull();

    ParameterMatcher route1Param = (ParameterMatcher)route1.PositionalMatchers[1];
    ParameterMatcher route2Param = (ParameterMatcher)route2.PositionalMatchers[1];

    route1Param.Name.ShouldBe("source");
    route2Param.Name.ShouldBe("source");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_with_optional_modifier()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("deploy {env} {env?}")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateParameterNamesError>();

    DuplicateParameterNamesError error = (DuplicateParameterNamesError)exception.SemanticErrors[0];
    error.ParameterName.ShouldBe("env");

    await Task.CompletedTask;
  }
}

}
