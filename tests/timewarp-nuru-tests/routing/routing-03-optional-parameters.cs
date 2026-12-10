#!/usr/bin/env -S dotnet --

#region Purpose
// Pins matching and binding of optional route parameters.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

  [TestTag("Routing")]
  public class OptionalParametersTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<OptionalParametersTests>();

    public static async Task Should_match_required_string_deploy_prod()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env}").WithHandler((string env) => $"env:{env}").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "prod"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("env:prod").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_not_match_missing_required_string_deploy()
    {
      using TestTerminal testTerminal = new();
#pragma warning disable RCS1163 // Unused parameter
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env}").WithHandler((string env) => { }).AsCommand().Done()
        .Build();
#pragma warning restore RCS1163 // Unused parameter

      int exitCode = await nuruApp.RunAsync(["deploy"]);

      exitCode.ShouldBe(1);

      await Task.CompletedTask;
    }

    public static async Task Should_match_optional_string_deploy_prod()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env?}").WithHandler((string? env) => $"env:{env}").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "prod"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("env:prod").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_optional_string_deploy_null()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env?}").WithHandler((string? env) => $"env:{env ?? "NULL"}").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("env:NULL").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_optional_integer_list_10()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("list {count:int?}").WithHandler((int? count) => $"count:{count}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["list", "10"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("count:10").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_optional_integer_list_null()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("list {count:int?}").WithHandler((int? count) => $"count:{count?.ToString(CultureInfo.InvariantCulture) ?? "NULL"}").AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["list"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("count:NULL").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_mixed_required_optional_deploy_prod_v1_0()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => $"env:{env},tag:{tag}").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "prod", "v1.0"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("env:prod,tag:v1.0").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_match_mixed_required_optional_deploy_prod_null()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => $"env:{env},tag:{tag ?? "NULL"}").AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "prod"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("env:prod,tag:NULL").ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_not_match_mixed_missing_required_deploy()
    {
      using TestTerminal testTerminal = new();
#pragma warning disable RCS1163 // Unused parameter
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => { }).AsCommand().Done()
        .Build();
#pragma warning restore RCS1163 // Unused parameter

      int exitCode = await nuruApp.RunAsync(["deploy"]);

      exitCode.ShouldBe(1);

      await Task.CompletedTask;
    }
  }

}
