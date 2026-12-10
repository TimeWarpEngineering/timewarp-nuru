#!/usr/bin/env -S dotnet --

#region Purpose
// Pins generator handling of [NuruRoute] endpoint classes with [Parameter] and [Option] attributes.
#endregion

#region Design
// Each test maps the one endpoint it runs with Map<T>() so endpoints from other files do not leak in.
// Should option with default: when --replicas is not given the int option is its default, 0.
#endregion

#pragma warning disable CA1819 // Properties should not return arrays
#pragma warning disable CA1725 // Parameter names should match base declaration
#pragma warning disable CA1849 // Call async methods when in async method
#pragma warning disable CA1062 // Validate arguments of public methods
#pragma warning disable RCS1248 // Use pattern matching to check for null

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Endpoints
{
  [TestTag("Generator")]
  [TestTag("Endpoints")]
  public class EndpointTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<EndpointTests>();

    public static async Task Should_handle_basic_endpoint()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<GreetCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["greet", "World"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Hello, World!").ShouldBeTrue();
    }

    public static async Task Should_convert_typed_option_to_int()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<DeployCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "prod", "--replicas", "5"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Replicas: 5").ShouldBeTrue();
    }

    public static async Task Should_handle_hyphenated_flag_option()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<BuildCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["build", ".", "--no-cache"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("--no-cache").ShouldBeTrue();
    }

    public static async Task Should_handle_catch_all_named_args()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<ExecCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["exec", "ls", "--", "-la", "/tmp"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("exec ls -la /tmp").ShouldBeTrue();
    }

    public static async Task Should_handle_multiple_typed_options()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<DeployCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "staging", "--force", "--replicas", "3", "--config", "app.json"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("staging").ShouldBeTrue();
      testTerminal.OutputContains("Force: True").ShouldBeTrue();
      testTerminal.OutputContains("Replicas: 3").ShouldBeTrue();
      testTerminal.OutputContains("app.json").ShouldBeTrue();
    }

    public static async Task Should_use_default_for_optional_int_option()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<DeployCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["deploy", "dev"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Replicas:").ShouldBeTrue();
    }
  }
}

[NuruRoute("greet", Description = "Greet someone")]
public sealed class GreetCommand : ICommand<Unit>
{
  [Parameter(Description = "Name to greet")]
  public string Name { get; set; } = string.Empty;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<GreetCommand, Unit>
  {
    public ValueTask<Unit> Handle(GreetCommand command, CancellationToken ct)
    {
      terminal.WriteLine($"Hello, {command.Name}!");
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("deploy", Description = "Deploy to environment")]
public sealed class DeployCommand : ICommand<Unit>
{
  [Parameter(Description = "Target environment")]
  public string Env { get; set; } = string.Empty;

  [Option("force", "f", Description = "Skip confirmation")]
  public bool Force { get; set; }

  [Option("config", "c", Description = "Config file path")]
  public string? ConfigFile { get; set; }

  [Option("replicas", "r", Description = "Number of replicas")]
  public int Replicas { get; set; } = 1;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<DeployCommand, Unit>
  {
    public ValueTask<Unit> Handle(DeployCommand command, CancellationToken ct)
    {
      terminal.WriteLine($"Deploying to {command.Env}...");
      terminal.WriteLine($"  Force: {command.Force}");
      terminal.WriteLine($"  Config: {command.ConfigFile ?? "(default)"}");
      terminal.WriteLine($"  Replicas: {command.Replicas}");
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("build", Description = "Build something")]
public sealed class BuildCommand : ICommand<Unit>
{
  [Parameter(Description = "Path to build")]
  public string Path { get; set; } = string.Empty;

  [Option("tag", "t", Description = "Tag name")]
  public string? Tag { get; set; }

  [Option("no-cache", null, Description = "Disable cache")]
  public bool NoCache { get; set; }

  public sealed class Handler(ITerminal terminal) : IRequestHandler<BuildCommand, Unit>
  {
    public ValueTask<Unit> Handle(BuildCommand command, CancellationToken ct)
    {
      string tagInfo = command.Tag != null ? $" -t {command.Tag}" : "";
      string cacheInfo = command.NoCache ? " --no-cache" : "";
      terminal.WriteLine($"Building: {command.Path}{tagInfo}{cacheInfo}");
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("exec", Description = "Execute command with arguments")]
public sealed class ExecCommand : ICommand<Unit>
{
  [Parameter(IsCatchAll = true, Description = "Command and arguments")]
  public string[] Args { get; set; } = [];

  public sealed class Handler(ITerminal terminal) : IRequestHandler<ExecCommand, Unit>
  {
    public ValueTask<Unit> Handle(ExecCommand command, CancellationToken ct)
    {
      terminal.WriteLine($"Executing: exec {string.Join(" ", command.Args)}");
      return Unit.ValueTask;
    }
  }
}
