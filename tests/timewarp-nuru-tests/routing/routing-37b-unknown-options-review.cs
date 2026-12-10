#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins unknown-option handling for required, discriminator, and literal-less routes and flag-typo edge cases (task 515); split from routing-37-unknown-options.cs.
#endregion

#region Design
// A missing required value option skips the route, but only after the unknown option is recorded, so the typo
// still gets a suggestion. A missing value with no unknown option stays Unknown command.
// An unbound discriminator flag (no bool parameter) must be present to match.
// A route with no leading literal records the unknown option once the rest of the route matches, before a
// missing required flag skips it.
// The token after a value-option typo is its value, so it does not count as an extra positional. A flag typo
// takes no value, so a stray word after it is an extra positional and the route does not fit.
// When a route has both a value option and a flag, the suggestion goes to the closest option.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.UnknownOptionReview
{

[TestTag("Routing")]
public class UnknownOptionReviewTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnknownOptionReviewTests>();

  public static async Task Should_suggest_required_value_option_for_close_typo()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("kanban create {title} --folder {folder}")
        .WithHandler((string title, string folder) => $"created:{title}|{folder}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["kanban", "create", "Title", "--foldr", "x"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--foldr'. Did you mean '--folder'?").ShouldBeTrue();
    testTerminal.OutputContains("created:").ShouldBeFalse();
  }

  public static async Task Should_suggest_discriminator_flag_for_close_typo()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("commit --amend").WithHandler(() => "commit:amend")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["commit", "--ammend"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--ammend'. Did you mean '--amend'?").ShouldBeTrue();
    testTerminal.OutputContains("commit:").ShouldBeFalse();
  }

  public static async Task Should_reject_unknown_option_beside_present_required_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("kanban create {title} --folder {folder}")
        .WithHandler((string title, string folder) => $"created:{title}|{folder}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["kanban", "create", "Title", "--folder", "f", "--repo", "x"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--repo'").ShouldBeTrue();
    testTerminal.OutputContains("created:").ShouldBeFalse();
  }

  public static async Task Should_still_run_route_with_required_option_present()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("kanban create {title} --folder {folder}")
        .WithHandler((string title, string folder) => $"created:{title}|{folder}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["kanban", "create", "Title", "--folder", "f"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("created:Title|f").ShouldBeTrue();
  }

  public static async Task Should_suggest_discriminator_flag_on_route_without_literal()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("--check-updates").WithHandler(() => "check-updates")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--check-update"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--check-update'. Did you mean '--check-updates'?").ShouldBeTrue();
    testTerminal.OutputContains("check-updates").ShouldBeFalse();
  }

  public static async Task Should_suggest_required_value_option_on_route_without_literal()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{file} --output {output}")
        .WithHandler((string file, string output) => $"readme:{file}|{output}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["readme", "--outpt", "out"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--outpt'. Did you mean '--output'?").ShouldBeTrue();
    testTerminal.OutputContains("readme:").ShouldBeFalse();
  }

  public static async Task Should_suggest_optional_value_option_on_route_without_literal()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{file} --output? {output?}")
        .WithHandler((string file, string? output) => $"readme:{file}|{output}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["readme", "--outpt", "out"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--outpt'. Did you mean '--output'?").ShouldBeTrue();
    testTerminal.OutputContains("readme:").ShouldBeFalse();
  }

  public static async Task Should_keep_unknown_command_for_missing_value_on_route_without_literal()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{file} --count {count:int}")
        .WithHandler((string file, int count) => $"readme:{file}|{count}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["readme", "--count"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
    testTerminal.OutputContains("readme:").ShouldBeFalse();
  }

  public static async Task Should_keep_unknown_command_for_flag_typo_with_extra_word()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("--check-updates").WithHandler(() => "check-updates")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--check-update", "extra"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
    testTerminal.ErrorContains("Did you mean").ShouldBeFalse();
    testTerminal.OutputContains("check-updates").ShouldBeFalse();
  }

  public static async Task Should_keep_unknown_command_for_flag_typo_with_extra_word_after_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{file} --check-updates")
        .WithHandler((string file) => $"readme:{file}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["readme", "--check-update", "extra"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
    testTerminal.ErrorContains("Did you mean").ShouldBeFalse();
    testTerminal.OutputContains("readme:").ShouldBeFalse();
  }

  public static async Task Should_keep_unknown_command_for_flag_typo_beside_value_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{file} --output {output} --force")
        .WithHandler((string file, string output, bool force) => $"readme:{file}|{output}|{force}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["readme", "--forc", "extra"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
    testTerminal.ErrorContains("Did you mean").ShouldBeFalse();
    testTerminal.OutputContains("readme:").ShouldBeFalse();
  }

  public static async Task Should_suggest_value_option_typo_beside_flag()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{file} --output {output} --force")
        .WithHandler((string file, string output, bool force) => $"readme:{file}|{output}|{force}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["readme", "--outpt", "out"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--outpt'. Did you mean '--output'?").ShouldBeTrue();
    testTerminal.OutputContains("readme:").ShouldBeFalse();
  }
}

}
