#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the end-of-options separator (--) handling in route matching.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class EndOfOptionsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EndOfOptionsTests>();

  public static async Task Should_match_end_of_options_with_catch_all_run_not_a_flag_file_txt()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run -- {*args}").WithHandler((string[] args) => $"args:[{string.Join(",", args)}]|len:{args.Length}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "--", "--not-a-flag", "file.txt"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("args:[--not-a-flag,file.txt]").ShouldBeTrue();
    testTerminal.OutputContains("len:2").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_parameter_before_end_of_options_execute_run_sh_verbose_file_txt()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("execute {script} -- {*args}").WithHandler((string script, string[] args) => $"script:{script}|args:[{string.Join(",", args)}]").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["execute", "run.sh", "--", "--verbose", "file.txt"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("script:run.sh").ShouldBeTrue();
    testTerminal.OutputContains("args:[--verbose,file.txt]").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_empty_args_after_separator_run()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run -- {*args}").WithHandler((string[] args) => $"args:[{string.Join(",", args)}]|len:{args.Length}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "--"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("args:[]").ShouldBeTrue();
    testTerminal.OutputContains("len:0").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_parse_options_before_separator_docker_run_detach_nginx_port_80()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run --detach -- {*cmd}").WithHandler((bool detach, string[] cmd) => $"detach:{detach}|cmd:[{string.Join(",", cmd)}]").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["docker", "run", "--detach", "--", "nginx", "--port", "80"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("detach:True").ShouldBeTrue();
    testTerminal.OutputContains("cmd:[nginx,--port,80]").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
