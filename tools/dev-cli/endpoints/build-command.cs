#region Purpose
// Build all TimeWarp.Nuru projects in dependency order using the Release configuration.
#endregion

#region Design
// Projects build one at a time to avoid framework resolution issues. The solution restore runs
// once up front, so the per-project builds skip restore.
// This list excludes benchmarks and samples. CI verifies samples in a separate job.
// Build timewarp-nuru-build first so its DLLs are available when timewarp-nuru packs.
// Build timewarp-nuru before the projects that reference it (mcphost, daemon, search)
// so GeneratePackageOnBuild first packs it in its own Release step (task 461).
// As a second guard, timewarp-nuru.csproj lists each DLL explicitly so a missing
// file fails the pack instead of silently leaving the build tasks out of the package.
#endregion

namespace DevCli;

[NuruRoute("build", Description = "Build all TimeWarp.Nuru projects")]
public sealed class BuildCommand : ICommand<Unit>
{
  [Option("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }

  internal sealed class Handler : IRequestHandler<BuildCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly IPackableProjectService PackableProjectService;

    public Handler(ITerminal terminal, IPackableProjectService packableProjectService)
    {
      Terminal = terminal;
      PackableProjectService = packableProjectService;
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

      Verbosity verbosity = command.Verbose ? Verbosity.Normal : Verbosity.Minimal;
      string[] projectsToBuild =
      [
        "source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj",
        "source/timewarp-nuru-build/timewarp-nuru-build.csproj",
        "source/timewarp-nuru/timewarp-nuru.csproj",
        "source/timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj",
        "source/timewarp-nuru-daemon/timewarp-nuru-daemon.csproj",
        "source/timewarp-nuru-search/timewarp-nuru-search.csproj",
        "source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj"
      ];

      PackageSetCheck.ClearPreviousPackages(repoRoot);
      foreach (string projectPath in projectsToBuild)
      {
        string fullPath = Path.Combine(repoRoot, projectPath);
        Terminal.WriteLine($"\nBuilding {projectPath}...");

        CommandResult buildCommandResult = DotNet.Build()
          .WithProject(fullPath)
          .WithConfiguration("Release")
          .WithNoRestore()
          .WithVerbosity(verbosity)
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

      string? mismatch = await PackageSetCheck.FindMismatchAsync(repoRoot, PackableProjectService, ct)
        .ConfigureAwait(false);
      if (mismatch is not null)
      {
        throw new InvalidOperationException($"Build package set mismatch: {mismatch}. Check the build list and artifacts/packages.");
      }

      Terminal.WriteLine("\nBuild completed successfully!");
      return Unit.Value;
    }
  }
}
