#!/usr/bin/env -S dotnet --

#region Purpose
// Pins options that may be repeated and collect into arrays or lists.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class RepeatedOptionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RepeatedOptionsTests>();

  public static async Task Should_match_basic_repeated_option_docker_run_env_A_B_C()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run --env {e}*")
      .WithHandler((string[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["docker", "run", "--env", "A", "--env", "B", "--env", "C"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("e:[A,B,C]").ShouldBeTrue();
    testTerminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_empty_repeated_option_docker_run()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run --env {e}*")
      .WithHandler((string[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["docker", "run"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("e:[]").ShouldBeTrue();
    testTerminal.OutputContains("len:0").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_typed_repeated_option_process_id_1_2_3()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("process --id {id:int}*")
      .WithHandler((int[] id) => $"id:[{string.Join(",", id)}]|len:{id.Length}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["process", "--id", "1", "--id", "2", "--id", "3"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("id:[1,2,3]").ShouldBeTrue();
    testTerminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_repeated_option_with_alias_docker_run_env_A_e_B_env_C()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run --env,-e {e}*")
      .WithHandler((string[] e) => $"e:[{string.Join(",", e)}]|len:{e.Length}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["docker", "run", "--env", "A", "-e", "B", "--env", "C"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("e:[A,B,C]").ShouldBeTrue();
    testTerminal.OutputContains("len:3").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_mixed_repeated_single_deploy_env_prod_tag_v1_v2_verbose()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {e} --tag {t}* --verbose")
      .WithHandler((string e, string[] t, bool verbose) => $"e:{e}|t:[{string.Join(",", t)}]|verbose:{verbose}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--env", "prod", "--tag", "v1", "--tag", "v2", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("e:prod").ShouldBeTrue();
    testTerminal.OutputContains("t:[v1,v2]").ShouldBeTrue();
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_single_value_repeated_option_run_flag_X()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run --flag {f}*")
      .WithHandler((string[] f) => $"f:[{string.Join(",", f)}]|len:{f.Length}")
      .AsCommand()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "--flag", "X"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("f:[X]").ShouldBeTrue();
    testTerminal.OutputContains("len:1").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
