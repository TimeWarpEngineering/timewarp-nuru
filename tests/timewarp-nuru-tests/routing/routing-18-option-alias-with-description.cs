#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for task 013: an option with both a short alias and a description must still match its long
// form.
#endregion

#region Design
// Bug reproduced: an option with both a short alias and a description, such as "--upper,-u|Convert to
// uppercase", failed to match its long form.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class OptionAliasWithDescriptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OptionAliasWithDescriptionTests>();

  public static async Task Should_match_option_alias_with_description_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello {name} --upper,-u|Convert to uppercase").WithHandler((string name, bool upper) => $"name:{name}|upper:{upper}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["hello", "World", "-u"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:World|upper:True").ShouldBeTrue();
  }

  public static async Task Should_match_option_alias_with_description_long_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello {name} --upper,-u|Convert to uppercase").WithHandler((string name, bool upper) => $"name:{name}|upper:{upper}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["hello", "World", "--upper"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:World|upper:True").ShouldBeTrue();
  }

  public static async Task Should_match_option_alias_with_description_omitted()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello {name} --upper,-u|Convert to uppercase").WithHandler((string name, bool upper) => $"name:{name}|upper:{upper}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["hello", "World"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:World|upper:False").ShouldBeTrue();
  }

  public static async Task Should_match_complex_pattern_with_description_deploy_dry_run_short()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --dry-run,-d|Preview mode").WithHandler((string env, bool dryRun) => $"env:{env}|dryRun:{dryRun}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "prod", "-d"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:prod|dryRun:True").ShouldBeTrue();
  }

  public static async Task Should_match_complex_pattern_with_description_deploy_dry_run_long()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --dry-run,-d|Preview mode").WithHandler((string env, bool dryRun) => $"env:{env}|dryRun:{dryRun}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "prod", "--dry-run"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:prod|dryRun:True").ShouldBeTrue();
  }
}

}
