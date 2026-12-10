#!/usr/bin/env -S dotnet --

#region Purpose
// Pins realistic multi-feature route sets that combine parameters, options and catch-alls.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class ComplexIntegrationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ComplexIntegrationTests>();

  public static async Task Should_match_docker_style_command()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run -i -t --env {e}* -- {*cmd}").WithHandler((bool i, bool t, string[] e, string[] cmd) => $"i:{i}|t:{t}|e:[{string.Join(",", e)}]|cmd:[{string.Join(",", cmd)}]").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["docker", "run", "-i", "-t", "--env", "A=1", "--env", "B=2", "--", "nginx", "--port", "80"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("i:True").ShouldBeTrue();
    testTerminal.OutputContains("t:True").ShouldBeTrue();
    testTerminal.OutputContains("e:[A=1,B=2]").ShouldBeTrue();
    testTerminal.OutputContains("cmd:[nginx,--port,80]").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_git_commit_with_aliases()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git commit --message,-m {msg} --amend --no-verify").WithHandler((string msg, bool amend, bool noVerify) => $"msg:{msg}|amend:{amend}|noVerify:{noVerify}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["git", "commit", "-m", "fix bug", "--amend"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("msg:fix bug").ShouldBeTrue();
    testTerminal.OutputContains("amend:True").ShouldBeTrue();
    testTerminal.OutputContains("noVerify:False").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_progressive_enhancement_build_verbose()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build {project?} --config? {cfg?} --verbose --watch").WithHandler((string? project, string? cfg, bool verbose, bool watch) => $"project:{project ?? "NULL"}|cfg:{cfg ?? "NULL"}|verbose:{verbose}|watch:{watch}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("project:NULL").ShouldBeTrue();
    testTerminal.OutputContains("cfg:NULL").ShouldBeTrue();
    testTerminal.OutputContains("verbose:True").ShouldBeTrue();
    testTerminal.OutputContains("watch:False").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_match_multi_valued_with_types_process_id_1_2_tag_A_run_sh()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("process --id {id:int}* --tag {t}* {script}").WithHandler((int[] id, string[] t, string script) => $"id:[{string.Join(",", id)}]|t:[{string.Join(",", t)}]|script:{script}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["process", "--id", "1", "--id", "2", "--tag", "A", "run.sh"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("id:[1,2]").ShouldBeTrue();
    testTerminal.OutputContains("t:[A]").ShouldBeTrue();
    testTerminal.OutputContains("script:run.sh").ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
