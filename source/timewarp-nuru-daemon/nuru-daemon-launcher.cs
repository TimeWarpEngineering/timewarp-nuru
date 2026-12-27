#region Purpose
// Start a served app's own serve route in the background and wait until it answers.
#endregion

#region Design
// The server must outlive the client and must not hold the client's standard streams: a shell that runs
// `$(app cmd)` waits for every writer of the pipe to close. So stdio is redirected (the server writes
// nothing when NURU_DAEMON_DETACHED=1), and on Linux setsid puts the server in its own session so a
// Ctrl+C in the client's terminal does not reach it. TimeWarp.Amuru's Shell.Builder awaits the process
// and owns its streams, which is the opposite of a detached daemon, so this type uses ProcessStartInfo
// directly, with RS0030 suppressed in this file only. The child is told the exact socket this client probes, so it
// listens there whatever its own options or working directory resolve to. If the child exits before it
// answers, another client may have started a server at the same moment; that child then exits with
// "already running". So StartAsync probes once more before it reports a failure.
#endregion

namespace TimeWarp.Nuru.Daemon;

internal static class NuruDaemonLauncher
{
  private const string SetsidPath = "/usr/bin/setsid";

  public static async Task<string?> StartAsync(NuruApp nuruApp, NuruDaemonOptions nuruDaemonOptions, string socketPath, NuruDaemonBuild nuruDaemonBuild, CancellationToken cancellationToken)
  {
    string name = nuruApp.CapabilitiesResponse.Name;
    string buildId = nuruDaemonBuild.Id;
    string? processPath = Environment.ProcessPath;
    if (processPath is null)
      return $"Error: cannot find this program's executable to start the {name} server.";

    List<string> arguments = [];
    string fileName = processPath;
    if (NuruDaemonPaths.IsDotNetHost(processPath))
    {
      string? entry = NuruDaemonPaths.GetEntryPath();
      if (entry is null || string.Equals(entry, processPath, StringComparison.Ordinal))
        return $"Error: cannot find this program's entry assembly to start the {name} server.";
      arguments.Add(entry);
    }

    arguments.AddRange(nuruDaemonOptions.ServeArguments);
    if (OperatingSystem.IsLinux() && File.Exists(SetsidPath))
    {
      arguments.Insert(0, fileName);
      fileName = SetsidPath;
    }

    using System.Diagnostics.Process? process = Start(fileName, arguments, socketPath);
    if (process is null)
      return $"Error: could not start the {name} server ({fileName}).";

    long deadline = Environment.TickCount64 + (long)nuruDaemonOptions.StartTimeout.TotalMilliseconds;
    NuruDaemonStatus? otherNuruDaemonStatus = null;
    while (Environment.TickCount64 < deadline)
    {
      NuruDaemonStatus? nuruDaemonStatus = await NuruDaemonClient.PingAsync(socketPath, cancellationToken).ConfigureAwait(false);
      if (nuruDaemonStatus?.BuildId == buildId)
        return null;
      otherNuruDaemonStatus = nuruDaemonStatus ?? otherNuruDaemonStatus;

      if (process.HasExited)
      {
        nuruDaemonStatus = await NuruDaemonClient.PingAsync(socketPath, cancellationToken).ConfigureAwait(false);
        if (nuruDaemonStatus?.BuildId == buildId)
          return null;
        if (nuruDaemonStatus is not null)
          return NuruDaemonClient.OtherBuildMessage(name, socketPath, nuruDaemonStatus, nuruDaemonBuild);
        string error = await ReadErrorAsync(process.StandardError, cancellationToken).ConfigureAwait(false);
        return $"Error: the {name} server exited with code {process.ExitCode.ToString(CultureInfo.InvariantCulture)} before it answered on {socketPath}.{error}";
      }

      await Task.Delay(50, cancellationToken).ConfigureAwait(false);
    }

    return otherNuruDaemonStatus is not null
      ? NuruDaemonClient.OtherBuildMessage(name, socketPath, otherNuruDaemonStatus, nuruDaemonBuild)
      : $"Error: the {name} server did not answer on {socketPath} within {nuruDaemonOptions.StartTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} s.";
  }

  private static async Task<string> ReadErrorAsync(StreamReader standardErrorStreamReader, CancellationToken cancellationToken)
  {
    using CancellationTokenSource timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellationTokenSource.CancelAfter(TimeSpan.FromMilliseconds(500));
    try
    {
      string text = (await standardErrorStreamReader.ReadToEndAsync(timeoutCancellationTokenSource.Token).ConfigureAwait(false)).Trim();
      return text.Length == 0 ? "" : " " + text;
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return "";
    }
    catch (IOException)
    {
      return "";
    }
  }

#pragma warning disable RS0030 // A detached daemon needs ProcessStartInfo; see Design.
  private static System.Diagnostics.Process? Start(string fileName, List<string> arguments, string socketPath)
  {
    System.Diagnostics.ProcessStartInfo processStartInfo = new(fileName)
    {
      UseShellExecute = false,
      RedirectStandardInput = true,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      WorkingDirectory = AppContext.BaseDirectory
    };
    foreach (string argument in arguments)
      processStartInfo.ArgumentList.Add(argument);
    processStartInfo.Environment[NuruDaemonServer.LaunchSocketEnvironmentVariable] = socketPath;
    processStartInfo.Environment[NuruDaemonServer.DetachedEnvironmentVariable] = "1";

    System.Diagnostics.Process? process = System.Diagnostics.Process.Start(processStartInfo);
    process?.StandardInput.Close();
    return process;
  }
#pragma warning restore RS0030
}
