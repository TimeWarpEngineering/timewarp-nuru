#!/usr/bin/env -S dotnet --

#region Purpose
// Pins basic route matching: literal routes and exact segment comparison.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class BasicMatchingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BasicMatchingTests>();

  public static async Task Should_match_exact_literal_status_delegate()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "healthy").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["status"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("healthy").ShouldBeTrue();
  }

  public static async Task Should_not_match_different_literal_version_delegate()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("status").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["version"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_match_multi_literal_git_status_delegate()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git status").WithHandler(() => "healthy").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "status"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("healthy").ShouldBeTrue();
  }

  public static async Task Should_not_match_different_multi_literal_git_commit_delegate()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("git status").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "commit"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_case_insensitive_status_delegate()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("status").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["STATUS"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_too_few_arguments_git_status_delegate()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("git status").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_not_match_extra_arguments_git_status_verbose_delegate()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("git status").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "status", "--verbose"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Should_match_empty_pattern_with_empty_input_delegate()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("").WithHandler(() => "healthy").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("healthy").ShouldBeTrue();
  }

  public static async Task Should_not_match_empty_pattern_with_anything_delegate()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("").WithHandler(() => { }).AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["anything"]);

    exitCode.ShouldBe(1);

    await Task.CompletedTask;
  }
}

}
