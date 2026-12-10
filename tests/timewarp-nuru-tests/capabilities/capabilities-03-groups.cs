#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the group path information in --capabilities output.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesGroups
{

[TestTag("Capabilities")]
public class CapabilitiesGroupTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesGroupTests>();

  public static async Task Should_include_group_path_when_route_has_group_prefix()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("admin")
        .Map("status").WithHandler(() => "admin status").Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"groupPath\":").ShouldBeTrue("Should contain groupPath array");
    testTerminal.OutputContains("\"admin\"").ShouldBeTrue("Should contain admin in groupPath");
    testTerminal.OutputContains("admin status").ShouldBeTrue("Should contain admin status pattern");

    await Task.CompletedTask;
  }

  public static async Task Should_include_multi_segment_group_path_for_nested_groups()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("admin")
        .WithGroupPrefix("config")
          .Map("get {key}").WithHandler((string key) => $"value-of-{key}").Done()
          .Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"groupPath\":").ShouldBeTrue("Should contain groupPath array");
    testTerminal.OutputContains("\"admin\"").ShouldBeTrue("Should contain admin in groupPath");
    testTerminal.OutputContains("\"config\"").ShouldBeTrue("Should contain config in groupPath");
    testTerminal.OutputContains("admin config get {key}").ShouldBeTrue("Should contain full pattern with prefix");

    await Task.CompletedTask;
  }

  public static async Task Should_place_ungrouped_commands_with_empty_group_path()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("version").WithHandler(() => "1.0.0").Done()
      .WithGroupPrefix("admin")
        .Map("status").WithHandler(() => "admin status").Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"pattern\": \"version\"").ShouldBeTrue("Should contain version pattern");
    testTerminal.OutputContains("\"pattern\": \"admin status\"").ShouldBeTrue("Should contain admin status in group");

    await Task.CompletedTask;
  }

  public static async Task Should_not_duplicate_grouped_commands()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("docker")
        .Map("run").WithHandler(() => "docker run").Done()
        .Map("ps").WithHandler(() => "docker ps").Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    string output = testTerminal.AllOutput;

    int runCount = CountOccurrences(output, "\"pattern\": \"docker run\"");
    runCount.ShouldBe(1, "docker run should appear exactly once");

    int psCount = CountOccurrences(output, "\"pattern\": \"docker ps\"");
    psCount.ShouldBe(1, "docker ps should appear exactly once");

    await Task.CompletedTask;
  }

  public static async Task Should_support_three_level_group_path()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("admin")
        .WithGroupPrefix("config")
          .WithGroupPrefix("db")
            .Map("status").WithHandler(() => "db status").Done()
            .Done()
          .Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"admin\"").ShouldBeTrue("Should contain admin in groupPath");
    testTerminal.OutputContains("\"config\"").ShouldBeTrue("Should contain config in groupPath");
    testTerminal.OutputContains("\"db\"").ShouldBeTrue("Should contain db in groupPath");
    testTerminal.OutputContains("admin config db status").ShouldBeTrue("Should contain full nested pattern");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_mixed_grouped_and_ungrouped_commands()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("help").WithHandler(() => "help").Done()
      .Map("version").WithHandler(() => "version").Done()
      .WithGroupPrefix("config")
        .Map("get {key}").WithHandler((string key) => $"get {key}").Done()
        .Map("set {key} {value}").WithHandler((string key, string value) => $"set {key}={value}").Done()
        .Done()
      .WithGroupPrefix("admin")
        .Map("status").WithHandler(() => "status").Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"pattern\": \"help\"").ShouldBeTrue("Should contain help pattern");
    testTerminal.OutputContains("\"pattern\": \"version\"").ShouldBeTrue("Should contain version pattern");
    testTerminal.OutputContains("admin status").ShouldBeTrue("Should contain admin status");
    testTerminal.OutputContains("config get {key}").ShouldBeTrue("Should contain config get");

    await Task.CompletedTask;
  }

  public static async Task Should_include_endpoint_details_in_grouped_commands()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("deploy")
        .Map("{env} --dry-run,-d").WithHandler((string env, bool dryRun) => $"deploy {env} dryRun={dryRun}")
          .WithDescription("Deploy to environment")
          .Done()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--capabilities"]);

    testTerminal.OutputContains("\"groupPath\":").ShouldBeTrue("Should contain groupPath");
    testTerminal.OutputContains("\"deploy\"").ShouldBeTrue("Should contain deploy in groupPath");
    testTerminal.OutputContains("deploy {env}").ShouldBeTrue("Should contain pattern");
    testTerminal.OutputContains("Deploy to environment").ShouldBeTrue("Should contain description");
    testTerminal.OutputContains("\"kind\":").ShouldBeTrue("Should contain kind field");
    testTerminal.OutputContains("\"name\": \"env\"").ShouldBeTrue("Should contain parameter name");
    testTerminal.OutputContains("\"name\": \"dry-run\"").ShouldBeTrue("Should contain option name");
    testTerminal.OutputContains("\"alias\": \"d\"").ShouldBeTrue("Should contain option alias");

    await Task.CompletedTask;
  }

  private static int CountOccurrences(string text, string pattern)
  {
    int count = 0;
    int index = 0;
    while ((index = text.IndexOf(pattern, index, StringComparison.Ordinal)) != -1)
    {
      count++;
      index += pattern.Length;
    }

    return count;
  }
}

}
