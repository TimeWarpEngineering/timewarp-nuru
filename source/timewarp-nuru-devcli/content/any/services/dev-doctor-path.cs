#region Purpose
// Helpers the `dev doctor` checks share (kanban task 611): find a command on PATH without
// running it, run a local command without throwing when it is missing, and find a directory's
// newest file.
#endregion
#region Design
// Find walks PATH itself (PATHEXT on Windows) so "is it installed" costs no process start and
// never runs an unknown binary. RunAsync wraps Shell.Builder with WithNoValidation and turns a
// missing executable (NotFound) or other start failure (Win32Exception) into null. A check can
// then report "not found". Every command a check runs here is local: no network call on the default run.
// NewestFile skips bin and obj folders, which hold build output rather than sources.
#endregion

namespace DevCli;

internal static class DevDoctorPath
{
  public static string? Find(string command)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(command);

    string? path = Environment.GetEnvironmentVariable("PATH");
    if (string.IsNullOrEmpty(path))
    {
      return null;
    }

    string[] extensions = OperatingSystem.IsWindows()
      ? [string.Empty, .. (Environment.GetEnvironmentVariable("PATHEXT") ?? ".EXE;.CMD;.BAT").Split(';', StringSplitOptions.RemoveEmptyEntries)]
      : [string.Empty];

    foreach (string directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
    {
      foreach (string extension in extensions)
      {
        string candidate;
        try
        {
          candidate = Path.Combine(directory.Trim('"'), command + extension);
        }
        catch (ArgumentException)
        {
          continue;
        }

        if (File.Exists(candidate))
        {
          return candidate;
        }
      }
    }

    return null;
  }

  public static async Task<CommandOutput?> RunAsync
  (
    string executable,
    string[] arguments,
    string workingDirectory,
    CancellationToken cancellationToken
  )
  {
    try
    {
      CommandOutput commandOutput = await Shell.Builder(executable)
        .WithArguments(arguments)
        .WithWorkingDirectory(workingDirectory)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      return commandOutput.NotFound ? null : commandOutput;
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }
  }

  public static string FirstLine(CommandOutput commandOutput)
  {
    ArgumentNullException.ThrowIfNull(commandOutput);

    string? line = commandOutput.Stderr.Split('\n').Select(text => text.Trim()).FirstOrDefault(text => text.Length > 0)
      ?? commandOutput.Stdout.Split('\n').Select(text => text.Trim()).FirstOrDefault(text => text.Length > 0);
    return line ?? $"exit code {commandOutput.ExitCode}";
  }

  public static FileInfo? NewestFile(string directory)
  {
    if (!Directory.Exists(directory))
    {
      return null;
    }

    EnumerationOptions enumerationOptions = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };
    FileInfo? newestFileInfo = null;
    foreach (string file in Directory.EnumerateFiles(directory, "*", enumerationOptions))
    {
      string relative = Path.GetRelativePath(directory, file);
      string[] segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
      if (segments.Take(segments.Length - 1).Any(segment => segment is "bin" or "obj"))
      {
        continue;
      }

      FileInfo fileInfo = new(file);
      if (newestFileInfo is null || fileInfo.LastWriteTimeUtc > newestFileInfo.LastWriteTimeUtc)
      {
        newestFileInfo = fileInfo;
      }
    }

    return newestFileInfo;
  }

  public static string Relative(string root, string path) =>
    Path.GetRelativePath(root, path).Replace('\\', '/');
}
