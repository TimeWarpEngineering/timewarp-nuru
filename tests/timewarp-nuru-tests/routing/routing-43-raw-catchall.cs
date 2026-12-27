#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins {**args}: every remaining token reaches the handler unchanged, including option-shaped
// tokens, "--", configuration overrides, and --help/--version. {*args} still fails closed.
// Also pins the grouped endpoint form, a fluent alias, and configuration side effects.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class RawCatchAllRoutingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RawCatchAllRoutingTests>();

  private static readonly string[] Tokens = ["-n", "-40", "+5", "--", "--lines=40", "-", ""];

  public static async Task Should_pass_every_token_through_a_default_raw_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(Tokens);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe(string.Join("|", Tokens));
  }

  public static async Task Should_pass_every_token_through_a_literal_prefixed_raw_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tail", .. Tokens]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe(string.Join("|", Tokens));
  }

  public static async Task Should_keep_slash_paths_and_hierarchical_overrides()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["/lines=40", "--Foo:Bar=1"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("/lines=40|--Foo:Bar=1");
  }

  public static async Task Should_match_an_empty_raw_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("");
  }

  public static async Task Should_pass_help_version_and_capabilities_through_a_default_raw_route()
  {
    using TestTerminal helpTestTerminal = new();
    NuruApp helpNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(helpTestTerminal)
      .Map("{**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();
    (await helpNuruApp.RunAsync(["--help"])).ShouldBe(0);
    helpTestTerminal.Output.Trim().ShouldBe("--help");

    using TestTerminal versionTestTerminal = new();
    NuruApp versionNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(versionTestTerminal)
      .Map("{**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();
    (await versionNuruApp.RunAsync(["--version"])).ShouldBe(0);
    versionTestTerminal.Output.Trim().ShouldBe("--version");

    using TestTerminal capabilitiesTestTerminal = new();
    NuruApp capabilitiesNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(capabilitiesTestTerminal)
      .Map("{**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();
    (await capabilitiesNuruApp.RunAsync(["--capabilities"])).ShouldBe(0);
    capabilitiesTestTerminal.Output.Trim().ShouldBe("--capabilities");
  }

  public static async Task Should_leave_app_help_when_the_raw_route_has_a_literal()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Commands:").ShouldBeTrue();
    testTerminal.OutputContains("-n").ShouldBeFalse();
  }

  public static async Task Should_pass_help_through_on_the_raw_command()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tail", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("--help");
    testTerminal.OutputContains("Parameters:").ShouldBeFalse();
  }

  public static async Task Should_pass_tail_dash_i_to_the_handler()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .AddRepl()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tail", "-i"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("-i");
  }

  public static async Task Should_reject_option_shaped_token_on_star_catchall()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{*args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["-n", "40"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '-n'").ShouldBeTrue();
    testTerminal.OutputContains("-n").ShouldBeFalse();
  }

  public static async Task Should_let_a_more_specific_route_keep_configuration_stripping()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .AddConfiguration()
      .UseTerminal(testTerminal)
      .Map("status").WithHandler(() => "status-hit").AsCommand().Done()
      .Map("{**args}").WithHandler((string[] args) => "raw:" + string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["status", "--Logging:LogLevel:Default=Debug"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("status-hit");
  }

  public static async Task Should_prefer_a_parameter_route_and_fall_through_to_raw()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {file}").WithHandler((string file) => "file:" + file).AsCommand().Done()
      .Map("tail {**args}").WithHandler((string[] args) => "raw:" + string.Join("|", args)).AsCommand().Done()
      .Build();

    (await nuruApp.RunAsync(["tail", "readme"])).ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("file:readme");
  }

  public static async Task Should_fall_through_to_raw_when_the_parameter_route_sees_an_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {file}").WithHandler((string file) => "file:" + file).AsCommand().Done()
      .Map("tail {**args}").WithHandler((string[] args) => "raw:" + string.Join("|", args)).AsCommand().Done()
      .Build();

    (await nuruApp.RunAsync(["tail", "-n", "40"])).ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("raw:-n|40");
  }

  public static async Task Should_pass_tokens_through_in_the_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("tail -n 40");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("-n|40").ShouldBeTrue();
  }

  public static async Task Should_pass_every_token_through_a_grouped_endpoint_raw_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Raw602TailCommand>()
      .Map<Raw602TailShowCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["raw602-tail", .. Tokens]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe(string.Join("|", Tokens));
  }

  public static async Task Should_pass_help_through_a_grouped_endpoint_raw_route()
  {
    using TestTerminal helpTestTerminal = new();
    NuruApp helpNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(helpTestTerminal)
      .Map<Raw602TailCommand>()
      .Map<Raw602TailShowCommand>()
      .Build();

    (await helpNuruApp.RunAsync(["raw602-tail", "--help"])).ShouldBe(0);
    helpTestTerminal.Output.Trim().ShouldBe("--help");
    helpTestTerminal.OutputContains("commands:").ShouldBeFalse();

    using TestTerminal shortTestTerminal = new();
    NuruApp shortNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(shortTestTerminal)
      .Map<Raw602TailCommand>()
      .Map<Raw602TailShowCommand>()
      .Build();

    (await shortNuruApp.RunAsync(["raw602-tail", "-h"])).ShouldBe(0);
    shortTestTerminal.Output.Trim().ShouldBe("-h");

    using TestTerminal versionTestTerminal = new();
    NuruApp versionNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(versionTestTerminal)
      .Map<Raw602TailCommand>()
      .Build();

    (await versionNuruApp.RunAsync(["raw602-tail", "--version"])).ShouldBe(0);
    versionTestTerminal.Output.Trim().ShouldBe("--version");

    using TestTerminal showTestTerminal = new();
    NuruApp showNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(showTestTerminal)
      .Map<Raw602TailCommand>()
      .Map<Raw602TailShowCommand>()
      .Build();

    (await showNuruApp.RunAsync(["raw602-tail", "show", "--help"])).ShouldBe(0);
    showTestTerminal.OutputContains("raw602-tail show").ShouldBeTrue();
    showTestTerminal.OutputContains("Show the log").ShouldBeTrue();
    showTestTerminal.Output.Trim().ShouldNotBe("show");
  }

  public static async Task Should_pass_every_token_through_a_raw_route_alias()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithAlias("t").WithHandler((string[] args) => string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t", .. Tokens]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe(string.Join("|", Tokens));
  }

  public static async Task Should_apply_a_configuration_override_and_keep_it_on_a_raw_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("tail {**args}")
        .WithHandler((string[] args, IConfiguration configuration) =>
          string.Join("|", args) + " cfg:" + (configuration["Tail:Lines"] ?? "unset"))
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tail", "--Tail:Lines=40"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("--Tail:Lines=40 cfg:40");
  }

  public static async Task Should_pass_a_flat_option_only_to_the_raw_handler()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("tail {**args}")
        .WithHandler((string[] args, IConfiguration configuration) =>
          string.Join("|", args) + " cfg:" + (configuration["lines"] ?? "unset"))
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tail", "--lines=40"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.Trim().ShouldBe("--lines=40 cfg:unset");
  }

  public static async Task Should_miss_a_raw_route_when_the_override_precedes_the_literal()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .AddConfiguration()
      .UseTerminal(testTerminal)
      .Map("tail {**args}").WithHandler((string[] args) => "raw:" + string.Join("|", args)).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["--Logging:LogLevel:Default=Debug", "tail", "-n", "4"]);

    exitCode.ShouldBe(1);
    testTerminal.OutputContains("raw:").ShouldBeFalse();
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
  }
}

[NuruRouteGroup("raw602-tail")]
internal abstract class Raw602TailGroup;

[NuruRoute("")]
internal sealed class Raw602TailCommand : Raw602TailGroup, IQuery<string>
{
  [Parameter(IsCatchAll = true, IsRaw = true)]
  public string[] Args { get; set; } = [];

  internal sealed class Handler : IRequestHandler<Raw602TailCommand, string>
  {
    public ValueTask<string> Handle(Raw602TailCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      _ = cancellationToken;
      return ValueTask.FromResult(string.Join("|", command.Args));
    }
  }
}

[NuruRoute("show", Description = "Show the log")]
internal sealed class Raw602TailShowCommand : Raw602TailGroup, IQuery<string>
{
  internal sealed class Handler : IRequestHandler<Raw602TailShowCommand, string>
  {
    public ValueTask<string> Handle(Raw602TailShowCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      _ = cancellationToken;
      return ValueTask.FromResult("show");
    }
  }
}
}
