#!/usr/bin/env -S dotnet --

#region Purpose
// Pins parser detection of duplicate option aliases in short and long forms.
#endregion

#region Design
// The duplicate short-form check must see through the comma alias syntax.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Parser
{

[TestTag("Parser")]
public class DuplicateOptionAliasTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DuplicateOptionAliasTests>();

  public static async Task Should_reject_duplicate_short_form_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build -v -v")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBe(1);
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateOptionAliasError>();

    DuplicateOptionAliasError duplicateOptionAliasError = (DuplicateOptionAliasError)patternException.SemanticErrors[0];
    duplicateOptionAliasError.IsLongForm.ShouldBeFalse();
    duplicateOptionAliasError.Alias.ShouldBe("v");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_long_form_options()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --verbose --verbose")
    );

    patternException.SemanticErrors.ShouldNotBeNull();
    patternException.SemanticErrors.Count.ShouldBe(1);
    patternException.SemanticErrors[0].ShouldBeOfType<DuplicateOptionAliasError>();

    DuplicateOptionAliasError duplicateOptionAliasError = (DuplicateOptionAliasError)patternException.SemanticErrors[0];
    duplicateOptionAliasError.IsLongForm.ShouldBeTrue();
    duplicateOptionAliasError.Alias.ShouldBe("verbose");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_long_form_with_value_parameter()
  {
    PatternException patternException = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --config {cfg} --config {cfg}")
    );

    patternException.SemanticErrors.ShouldNotBeNull();

    List<DuplicateOptionAliasError> aliasErrors =
      [.. patternException.SemanticErrors.OfType<DuplicateOptionAliasError>()];
    aliasErrors.ShouldNotBeEmpty();
    aliasErrors[0].IsLongForm.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_allow_distinct_short_and_long_forms()
  {
    CompiledRoute compiledRoute = Should.NotThrow(() => PatternParser.Parse("build -v --verbose"));

    compiledRoute.ShouldNotBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_allow_unique_long_forms()
  {
    CompiledRoute compiledRoute = Should.NotThrow(() => PatternParser.Parse("build --verbose --quiet"));

    compiledRoute.ShouldNotBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_short_alias_colliding_across_options()
  {
    Exception exception = Should.Throw<Exception>(() =>
      PatternParser.Parse("show --edit,-e --extract,-e")
    );

    exception.Message.ShouldContain("duplicate", Case.Insensitive);
    exception.Message.ShouldContain("e");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_long_form_colliding_with_aliased_option()
  {
    Exception exception = Should.Throw<Exception>(() =>
      PatternParser.Parse("build --verbose,-v --verbose")
    );

    exception.Message.ShouldContain("duplicate", Case.Insensitive);
    exception.Message.ShouldContain("verbose");

    await Task.CompletedTask;
  }
}

}
