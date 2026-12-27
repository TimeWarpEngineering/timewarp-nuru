#!/usr/bin/env -S dotnet --

#region Purpose
// Pins matching and binding of optional route parameters.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

  public enum DeploymentStage { Dev, Prod }

  [TestTag("Routing")]
  public class OptionalParametersTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<OptionalParametersTests>();

    public static async Task Should_use_delegate_defaults_only_for_omitted_arguments()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("welcome {name?} --count? {count:int}")
        .WithHandler((string name = "a \"guest\"", int count = 7) => $"{name}:{count}")
        .AsCommand().Done()
        .Build();

      (await nuruApp.RunAsync(["welcome"])).ShouldBe(0);
      testTerminal.OutputContains("a \"guest\":7").ShouldBeTrue();
      (await nuruApp.RunAsync(["welcome", "Sam", "--count", "0"])).ShouldBe(0);
      testTerminal.OutputContains("Sam:0").ShouldBeTrue();
      (await nuruApp.RunAsync(["welcome", "--json-args", """{"name":"Jo"}"""])).ShouldBe(0);
      testTerminal.OutputContains("Jo:7").ShouldBeTrue();
    }

    public static async Task Should_keep_enum_default_with_registered_converter()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddTypeConverter(new EnumTypeConverter<DeploymentStage>())
        .Map("stage --stage? {deploymentStage:DeploymentStage}")
        .WithHandler((DeploymentStage deploymentStage = DeploymentStage.Prod) => $"stage:{deploymentStage}")
        .AsCommand().Done()
        .Build();

      (await nuruApp.RunAsync(["stage"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("stage:Prod");
      (await nuruApp.RunAsync(["stage", "--stage", "Dev"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("stage:Dev");
    }

    public static async Task Should_keep_null_defaults_for_integer_and_enum_options()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("inspect --count? {count:int} --stage? {deploymentStage}")
        .WithHandler((int? count = null, DeploymentStage? deploymentStage = null) =>
          $"count:{count?.ToString(CultureInfo.InvariantCulture) ?? "null"},stage:{deploymentStage?.ToString() ?? "null"}")
        .AsCommand().Done()
        .Build();

      (await nuruApp.RunAsync(["inspect"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("count:null,stage:null");
      (await nuruApp.RunAsync(["inspect", "--count", "0", "--stage", "Dev"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("count:0,stage:Dev");
    }

    public static async Task Should_keep_null_default_with_registered_converter()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddTypeConverter(new EnumTypeConverter<DeploymentStage>())
        .Map("target --stage? {deploymentStage:DeploymentStage}")
        .WithHandler((DeploymentStage? deploymentStage = null) => $"stage:{deploymentStage?.ToString() ?? "null"}")
        .AsCommand().Done()
        .Build();

      (await nuruApp.RunAsync(["target"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("stage:null");
      (await nuruApp.RunAsync(["target", "--stage", "Prod"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("stage:Prod");
    }

    public static async Task Should_default_an_optional_option_value_in_argv_and_json()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("items --count? {count:int?}")
        .WithHandler((int count = 7) => $"count:{count}").AsQuery().Done()
        .Build();

      (await nuruApp.RunAsync(["items"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("count:7");
      testTerminal.ClearOutput();
      (await nuruApp.RunAsync(["items", "--count"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("count:7");
      testTerminal.ClearOutput();
      (await nuruApp.RunAsync(["items", "--json-args", "{}"])).ShouldBe(0);
      testTerminal.Output.ShouldContain("count:7");
      (await nuruApp.RunAsync(["items", "--json-args", """{"count":0}"""])).ShouldBe(0);
      testTerminal.Output.ShouldContain("count:0");
    }

    public static string Price(decimal amount = 1.25m) => amount == 1.25m ? "default price" : "custom price";

    public static async Task Should_use_method_parameter_default_for_optional_decimal()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("price {amount:decimal?}").WithHandler(Price).AsCommand().Done()
        .Build();

      (await nuruApp.RunAsync(["price"])).ShouldBe(0);
      testTerminal.OutputContains("default price").ShouldBeTrue();
    }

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
