#region Purpose
// The `dev doctor` check of area dev-cli: `./bin/dev` exists and is not
// older than its tools/dev-cli sources or root build inputs.
#endregion
#region Design
// Missing fails: gates and walks call ./bin/dev. Stale warns: the old binary still runs, but
// without the newest commands or fixes. A repo with no tools/dev-cli/dev.cs passes, since
// there is nothing to install. bin and obj folders under tools/dev-cli are build output and
// do not count as newer sources.
//
// This check must work when ./bin/dev is missing and doctor runs as the runfile
// (`dotnet run tools/dev-cli/dev.cs doctor`): it reads only files and never starts ./bin/dev
// on RunAsync.
//
// The fix is Local: ./bin is gitignored build output. With ./bin/dev present it runs
// `./bin/dev self-install`; without it, `dotnet run tools/dev-cli/dev.cs -- self-install`.
// Either way the working directory is the repo root, which self-install uses to find the
// output folder.
#endregion

namespace DevCli;

internal sealed class DevBinaryDoctorCheck : IDevDoctorCheck
{
  private static readonly string[] RootInputs = ["Directory.Packages.props", "Directory.Build.props", "global.json"];

  public string Name => "dev-binary";

  public string Area => DevDoctorChecks.DevCliArea;

  public static string BinaryPath(string repoRoot) =>
    Path.Combine(repoRoot, "bin", OperatingSystem.IsWindows() ? "dev.exe" : "dev");

  public static void MarkInstalled(string repoRoot) =>
    File.SetLastWriteTimeUtc(BinaryPath(repoRoot), DateTime.UtcNow);

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    string devCliDirectory = Path.Combine(devDoctorContext.RepoRoot, "tools", "dev-cli");
    if (!File.Exists(Path.Combine(devCliDirectory, "dev.cs")))
    {
      return ValueTask.FromResult(DevDoctorCheckResult.Pass("no tools/dev-cli/dev.cs; nothing to install"));
    }

    string binaryPath = BinaryPath(devDoctorContext.RepoRoot);
    if (!File.Exists(binaryPath))
    {
      return ValueTask.FromResult
      (
        DevDoctorCheckResult.Fail("./bin/dev is missing", "dotnet run tools/dev-cli/dev.cs -- self-install", DevDoctorFix.Local)
      );
    }

    DateTime binaryTime = File.GetLastWriteTimeUtc(binaryPath);
    FileInfo? newestFileInfo = DevDoctorPath.NewestFile(devCliDirectory);
    foreach (string input in RootInputs)
    {
      FileInfo inputFileInfo = new(Path.Combine(devDoctorContext.RepoRoot, input));
      if (inputFileInfo.Exists && (newestFileInfo is null || inputFileInfo.LastWriteTimeUtc > newestFileInfo.LastWriteTimeUtc))
      {
        newestFileInfo = inputFileInfo;
      }
    }

    if (newestFileInfo is not null && newestFileInfo.LastWriteTimeUtc > binaryTime)
    {
      string relative = DevDoctorPath.Relative(devDoctorContext.RepoRoot, newestFileInfo.FullName);
      return ValueTask.FromResult
      (
        DevDoctorCheckResult.Warn($"./bin/dev is older than {relative}", "./bin/dev self-install", DevDoctorFix.Local)
      );
    }

    return ValueTask.FromResult(DevDoctorCheckResult.Pass("./bin/dev is up to date with its sources and root build inputs"));
  }

  public async ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    string binaryPath = BinaryPath(devDoctorContext.RepoRoot);
    (string executable, string[] arguments, string display) = File.Exists(binaryPath)
      ? (binaryPath, new[] { "self-install" }, "./bin/dev self-install")
      : ("dotnet", ["run", Path.Combine("tools", "dev-cli", "dev.cs"), "--", "self-install"], "dotnet run tools/dev-cli/dev.cs -- self-install");

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync(executable, arguments, devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    if (commandOutput is null)
    {
      return DevDoctorFixOutcome.Failed($"{display}: could not start {executable}");
    }

    return commandOutput.ExitCode == 0
      ? DevDoctorFixOutcome.Done($"ran {display}")
      : DevDoctorFixOutcome.Failed($"{display} exited {commandOutput.ExitCode}: {DevDoctorPath.FirstLine(commandOutput)}");
  }
}
