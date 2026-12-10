#region Purpose
// Build all TimeWarp.Nuru projects in dependency order using the Release configuration.
#endregion

#region Design
// Projects build one at a time to avoid framework resolution issues. The solution restore runs
// once up front, so the per-project builds skip restore.
// Some projects are intentionally not built: timewarp-nuru-repl needs NuruApp properties not yet
// implemented, timewarp-nuru-testapp-delegates has a catch-all parameter generator bug, and
// benchmarks and samples are not needed for CI validation.
// Order matters: timewarp-nuru-build must build before timewarp-nuru because timewarp-nuru
// includes its output DLLs in the NuGet package via wildcard. timewarp-nuru also builds before mcp
// so its first pack (GeneratePackageOnBuild) happens in its own step with the build-task payload
// present. Otherwise the mcp ProjectReference side-effect-packs timewarp-nuru first and produces
// hollow nupkgs. The explicit payload includes in timewarp-nuru.csproj are a second guard.
#endregion

namespace DevCli;

[NuruRoute("build", Description = "Build all TimeWarp.Nuru projects")]
public sealed class BuildCommand : ICommand<Unit>
{
  [Option("clean", "c", Description = "Clean before building")]
  public bool Clean { get; set; }

  [Option("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }

  internal sealed class Handler : IRequestHandler<BuildCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(BuildCommand command, CancellationToken ct)
    {
      string? repoRoot = Git.FindRoot();

      if (repoRoot is null)
      {
        throw new InvalidOperationException("Could not find git repository root (.git not found)");
      }

      if (!File.Exists(Path.Combine(repoRoot, "timewarp-nuru.slnx")))
      {
        throw new InvalidOperationException("Could not find repository root (timewarp-nuru.slnx not found)");
      }

      Terminal.WriteLine("Building TimeWarp.Nuru library...");
      Terminal.WriteLine($"Working from: {repoRoot}");

      Terminal.WriteLine("\nRestoring packages...");
      CommandResult restoreCommandResult = DotNet.Restore()
        .WithProject(Path.Combine(repoRoot, "timewarp-nuru.slnx"))
        .Build();

      if (await restoreCommandResult.RunAsync() != 0)
      {
        throw new InvalidOperationException("Restore failed!");
      }

      if (command.Clean)
      {
        Terminal.WriteLine("\nCleaning before build...");
        string verbosity = command.Verbose ? "normal" : "minimal";

        CommandResult cleanCommandResult = DotNet.Clean()
          .WithProject(Path.Combine(repoRoot, "timewarp-nuru.slnx"))
          .WithVerbosity(verbosity)
          .Build();

        if (await cleanCommandResult.RunAsync() != 0)
        {
          throw new InvalidOperationException("Clean failed!");
        }
      }

      string[] projectsToBuild =
      [
        "source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj",
        "source/timewarp-nuru-build/timewarp-nuru-build.csproj",
        "source/timewarp-nuru/timewarp-nuru.csproj",
        "source/timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj",
        "source/timewarp-nuru-daemon/timewarp-nuru-daemon.csproj",
        "source/timewarp-nuru-mcp/timewarp-nuru-mcp.csproj",
        "source/timewarp-nuru-search/timewarp-nuru-search.csproj",
        "source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj"
      ];

      string verbosityLevel = command.Verbose ? "normal" : "minimal";

      foreach (string projectPath in projectsToBuild)
      {
        string fullPath = Path.Combine(repoRoot, projectPath);
        Terminal.WriteLine($"\nBuilding {projectPath}...");

        CommandResult buildCommandResult = DotNet.Build()
          .WithProject(fullPath)
          .WithConfiguration("Release")
          .WithNoRestore()
          .WithVerbosity(verbosityLevel)
          .Build();

        if (command.Verbose)
        {
          Terminal.WriteLine(buildCommandResult.ToCommandString());
        }

        int exitCode = await buildCommandResult.RunAsync();

        if (exitCode != 0)
        {
          throw new InvalidOperationException($"Failed to build {projectPath}!");
        }
      }

      Terminal.WriteLine("\nBuild completed successfully!");
      return Unit.Value;
    }
  }
}
