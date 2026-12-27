#region Purpose
// Installs the dev CLI executable locally
#endregion
#region Design
// Uses dotnet publish to create the binary in ./bin
// Incremental publish can reuse an older binary after a global.json edit. Record the
// successful install time so doctor clears the stale warning even when compilation was skipped.
// Rollback catches IOException only, so no general-exception catch is needed.
// Windows: rename running dev.exe -> dev.exe.old before publish so the new
// binary can replace it; on success best-effort delete the .old;
// on publish failure move .old back.
#endregion

namespace DevCli;

[NuruRoute("self-install", Description = "AOT compile dev CLI to ./bin")]
internal sealed class SelfInstallCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<SelfInstallCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(SelfInstallCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);

      string? repoRoot = Git.FindRoot();
      if (repoRoot is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string devCliPath = Path.Combine(repoRoot, "tools", "dev-cli", "dev.cs");
      string outputDir = Path.Combine(repoRoot, "bin");

      string? targetExe = null;
      string? oldExe = null;
      bool renamed = false;

      if (OperatingSystem.IsWindows())
      {
        targetExe = Path.Combine(outputDir, "dev.exe");
        oldExe = targetExe + ".old";

        if (File.Exists(targetExe))
        {
          if (File.Exists(oldExe))
          {
            File.Delete(oldExe);
          }

          File.Move(targetExe, oldExe, overwrite: true);
          renamed = true;
        }
      }

      Terminal.WriteLine("Publishing dev CLI...");

      CommandOutput commandOutput = await DotNet.Publish(devCliPath)
        .WithOutput(outputDir)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (!commandOutput.Success)
      {
        Terminal.WriteLine("=== BUILD FAILED ===");
        Terminal.WriteLine($"Exit code: {commandOutput.ExitCode}");
        Terminal.WriteLine("=== STDOUT ===");
        Terminal.WriteLine(commandOutput.Stdout);
        Terminal.WriteLine("=== STDERR ===");
        Terminal.WriteLine(commandOutput.Stderr);

        if (renamed && targetExe is not null && oldExe is not null && File.Exists(oldExe))
        {
          try
          {
            File.Move(oldExe, targetExe, overwrite: true);
            Terminal.WriteLine("Rolled back to previous version.");
          }
          catch (IOException)
          {
            Terminal.WriteLine($"WARNING: Could not restore {targetExe}. Old version at {oldExe}");
          }
        }

        Terminal.WriteErrorLine("Self-install failed!".Red());
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      DevBinaryDoctorCheck.MarkInstalled(repoRoot);

      if (renamed && oldExe is not null)
      {
        WindowsExeReplace.TryDeleteOldExecutable(oldExe, Terminal);
      }

      Terminal.WriteLine($"Successfully installed dev CLI to {outputDir}".Green());
      return Unit.Value;
    }
  }
}

