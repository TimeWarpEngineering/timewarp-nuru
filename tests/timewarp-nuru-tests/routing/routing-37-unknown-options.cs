#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that unknown options fail closed: exit 1, name the option, and suggest a close match (task 515).
#endregion

#region Design
// A mutating command with options that receives an option it does not declare must fail instead of running.
// An alias block must skip to its own label, not the primary route's skip label; otherwise a failed option
// guard on an alias loops.
// Only standalone runs test rejection of --Section:Key=value because other apps in the combined
// compilation enable configuration for every builder.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class UnknownOptionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnknownOptionTests>();

  public static async Task Should_reject_misspelled_deploy_options_and_preserve_absolute_paths()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --dry-run --tag? {tag?}")
        .WithHandler((string env, bool dryRun, string? tag) => $"deployed:{env}|{dryRun}|{tag}")
        .AsCommand().Done()
      .Map("open {file}").WithHandler((string file) => $"opened:{file}").AsQuery().Done()
      .Build();

    foreach (string option in new[] { "--dry-rnu", "--dry-rnu=true", "--tga=v1" })
    {
      testTerminal.Clear();
      int exitCode = await nuruApp.RunAsync(["deploy", "prod", option]);
      exitCode.ShouldBe(1);
      testTerminal.ErrorContains($"Unknown option '{option.Split('=')[0]}'").ShouldBeTrue();
      testTerminal.OutputContains("deployed:").ShouldBeFalse();
    }

#if !JARIBU_MULTI
    testTerminal.Clear();
    (await nuruApp.RunAsync(["deploy", "prod", "--Section:Key=value"])).ShouldBe(1);
    testTerminal.ErrorContains("Unknown option").ShouldBeTrue();
    testTerminal.OutputContains("deployed:").ShouldBeFalse();
#endif

    foreach (string path in new[] { "/tmp/ab", "/tmp/a=b", "/src:/dst" })
    {
      testTerminal.Clear();
      int exitCode = await nuruApp.RunAsync(["open", path]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains($"opened:{path}").ShouldBeTrue();
    }
  }

  public static async Task Should_reject_unknown_option_on_route_with_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("kanban create {title} --folder? {folder?}")
        .WithHandler((string title, string? folder) => $"created:{title}|{folder}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["kanban", "create", "Title", "--repo", "timewarp-architecture"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--repo'").ShouldBeTrue();
    testTerminal.OutputContains("created:").ShouldBeFalse();
  }

  public static async Task Should_suggest_closest_declared_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose --config? {mode?}")
        .WithHandler((bool verbose, string? mode) => $"build:{verbose}|{mode}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--verbos"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--verbos'. Did you mean '--verbose'?").ShouldBeTrue();
    testTerminal.OutputContains("build:").ShouldBeFalse();
  }

  public static async Task Should_not_suggest_when_no_declared_option_is_close()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose").WithHandler((bool verbose) => $"build:{verbose}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "--target-framework"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--target-framework'").ShouldBeTrue();
    testTerminal.ErrorContains("Did you mean").ShouldBeFalse();
  }

  public static async Task Should_name_option_without_its_equals_value()
  {
    NuruUnknownOption.FormatMessage("--confg=Debug", ["--config", "-c"])
      .ShouldBe("Unknown option '--confg'. Did you mean '--config'?");
    NuruUnknownOption.FormatMessage("-k=Debug", ["--config", "-c"])
      .ShouldBe("Unknown option '-k'. Use --help for usage.");
    await Task.CompletedTask;
  }

  public static async Task Should_treat_numbers_dash_and_separator_as_non_options()
  {
    NuruUnknownOption.IsOptionLike("-5").ShouldBeFalse();
    NuruUnknownOption.IsOptionLike("-1.5e10").ShouldBeFalse();
    NuruUnknownOption.IsOptionLike("-").ShouldBeFalse();
    NuruUnknownOption.IsOptionLike("--").ShouldBeFalse();
    NuruUnknownOption.IsOptionLike("value").ShouldBeFalse();
    NuruUnknownOption.IsOptionLike("-x").ShouldBeTrue();
    NuruUnknownOption.IsOptionLike("--repo").ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Should_reject_unknown_short_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --force,-f").WithHandler((string env, bool force) => $"deploy:{env}|{force}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "prod", "-x"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '-x'. Use --help for usage.").ShouldBeTrue();
    testTerminal.OutputContains("deploy:").ShouldBeFalse();
  }

  public static async Task Should_still_accept_declared_options_and_negative_numbers()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("shift {by:int} {scale:double} --verbose")
        .WithHandler((int by, double scale, bool verbose) => $"shift:{by}|{scale}|{verbose}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["shift", "-5", "-1.5e10", "--verbose"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("shift:-5|-15000000000|True").ShouldBeTrue();
  }

  public static async Task Should_keep_option_shaped_tokens_after_separator_as_positionals()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run {*args} --verbose")
        .WithHandler((string[] args, bool verbose) => $"run:{string.Join(",", args)}|{verbose}")
        .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "--verbose", "a", "--", "--not-mine", "-x"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("run:a,--not-mine,-x|True").ShouldBeTrue();
  }

  public static async Task Should_accept_real_positionals_in_catch_all()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("exec {*args}").WithHandler((string[] args) => $"exec:{string.Join(",", args)}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["exec", "ls", "-5", "readme.md"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("exec:ls,-5,readme.md").ShouldBeTrue();
  }

  public static async Task Should_reject_unknown_option_before_separator_in_catch_all()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("exec {*args}").WithHandler((string[] args) => $"exec:{string.Join(",", args)}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["exec", "ls", "-la"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '-la'").ShouldBeTrue();
    testTerminal.OutputContains("exec:").ShouldBeFalse();
  }

  public static async Task Should_reject_unknown_option_on_default_catch_all_route()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("{*args}").WithHandler((string[] args) => $"default:{string.Join(",", args)}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["anything", "--unknown"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--unknown'").ShouldBeTrue();
    testTerminal.OutputContains("default:").ShouldBeFalse();
  }

  public static async Task Should_keep_unknown_command_for_extra_non_option_token()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}").WithHandler((string name) => $"hello:{name}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["greet", "bob", "extra"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
    testTerminal.ErrorContains("Unknown option").ShouldBeFalse();
  }

  public static async Task Should_reject_unknown_option_on_route_without_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}").WithHandler((string name) => $"hello:{name}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["greet", "bob", "--loud"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--loud'").ShouldBeTrue();
    testTerminal.OutputContains("hello:").ShouldBeFalse();
  }

  public static async Task Should_reject_extra_positional_on_route_with_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose").WithHandler((bool verbose) => $"build:{verbose}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["build", "stray"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();
    testTerminal.OutputContains("build:").ShouldBeFalse();
  }

  public static async Task Should_let_a_later_route_match_when_one_route_saw_unknown_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy prod").WithHandler(() => "deploy:prod")
      .AsCommand().Done()
      .Map("deploy {env} --dry-run").WithHandler((string env, bool dryRun) => $"deploy:{env}|{dryRun}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "prod", "--dry-run"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("deploy:prod|True").ShouldBeTrue();
  }

  public static async Task Should_reject_unknown_option_on_alias_with_failed_option_guard()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T515MakeCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t515-mk", "--bogus", "--folder"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--bogus'").ShouldBeTrue();
    testTerminal.OutputContains("t515-make:").ShouldBeFalse();
  }

  public static async Task Should_run_alias_with_option_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T515MakeCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t515-mk", "--folder", "f"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("t515-make:f").ShouldBeTrue();
  }

  public static async Task Should_reject_unknown_option_in_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("build --verbos");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("build --verbose").WithHandler((bool verbose) => $"build:{verbose}")
      .AsCommand().Done()
      .AddRepl(replOptions => replOptions.ContinueOnError = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.ErrorContains("Unknown option '--verbos'. Did you mean '--verbose'?").ShouldBeTrue();
    testTerminal.OutputContains("build:").ShouldBeFalse();
  }
}

[NuruRoute("t515-make", Description = "Alias option-guard fixture (515)")]
[NuruRouteAlias("t515-mk")]
public sealed class T515MakeCommand : ICommand<Unit>
{
  [Option("folder", Description = "Target folder")]
  public string Folder { get; set; } = null!;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<T515MakeCommand, Unit>
  {
    public async ValueTask<Unit> Handle(T515MakeCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync($"t515-make:{command.Folder}").ConfigureAwait(false);
      return default;
    }
  }
}

}
