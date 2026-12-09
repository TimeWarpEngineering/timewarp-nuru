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
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build -v -v")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors.Count.ShouldBe(1);
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateOptionAliasError>();

    DuplicateOptionAliasError error = (DuplicateOptionAliasError)exception.SemanticErrors[0];
    error.IsLongForm.ShouldBeFalse();
    error.Alias.ShouldBe("v");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_long_form_options()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --verbose --verbose")
    );

    exception.SemanticErrors.ShouldNotBeNull();
    exception.SemanticErrors.Count.ShouldBe(1);
    exception.SemanticErrors[0].ShouldBeOfType<DuplicateOptionAliasError>();

    DuplicateOptionAliasError error = (DuplicateOptionAliasError)exception.SemanticErrors[0];
    error.IsLongForm.ShouldBeTrue();
    error.Alias.ShouldBe("verbose");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_duplicate_long_form_with_value_parameter()
  {
    PatternException exception = Should.Throw<PatternException>(() =>
      PatternParser.Parse("build --config {cfg} --config {cfg}")
    );

    exception.SemanticErrors.ShouldNotBeNull();

    List<DuplicateOptionAliasError> aliasErrors =
      [.. exception.SemanticErrors.OfType<DuplicateOptionAliasError>()];
    aliasErrors.ShouldNotBeEmpty();
    aliasErrors[0].IsLongForm.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_allow_distinct_short_and_long_forms()
  {
    CompiledRoute route = Should.NotThrow(() => PatternParser.Parse("build -v --verbose"));

    route.ShouldNotBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_allow_unique_long_forms()
  {
    CompiledRoute route = Should.NotThrow(() => PatternParser.Parse("build --verbose --quiet"));

    route.ShouldNotBeNull();

    await Task.CompletedTask;
  }

  public static async Task Should_reject_short_alias_colliding_across_options()
  {
    Exception ex = Should.Throw<Exception>(() =>
      PatternParser.Parse("show --edit,-e --extract,-e")
    );

    ex.Message.ShouldContain("duplicate", Case.Insensitive);
    ex.Message.ShouldContain("e");

    await Task.CompletedTask;
  }

  public static async Task Should_reject_long_form_colliding_with_aliased_option()
  {
    Exception ex = Should.Throw<Exception>(() =>
      PatternParser.Parse("build --verbose,-v --verbose")
    );

    ex.Message.ShouldContain("duplicate", Case.Insensitive);
    ex.Message.ShouldContain("verbose");

    await Task.CompletedTask;
  }
}

}
