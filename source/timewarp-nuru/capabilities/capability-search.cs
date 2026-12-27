#region Purpose
// Runs the external search tool for --capabilities --search and forwards its result.
#endregion

namespace TimeWarp.Nuru;

[EditorBrowsable(EditorBrowsableState.Never)]
public static class CapabilitySearch
{
  public static async Task<int> SearchAsync(ITerminal terminal, string? name, string query, string? groupFilter = null)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    List<string> arguments = ["search", "--cli", name ?? Assembly.GetEntryAssembly()!.GetName().Name!];
    if (groupFilter is not null)
      arguments.AddRange(["--group", groupFilter]);
    arguments.AddRange(["--query", query]);

    CommandOutput commandOutput;
    try
    {
      commandOutput = await Shell.Builder("nuru")
        .WithArguments([.. arguments])
        .WithNoValidation()
        .CaptureAsync().ConfigureAwait(false);
    }
    catch (Win32Exception win32Exception) when (win32Exception.NativeErrorCode == 2)
    {
      await terminal.WriteErrorLineAsync("Search requires TimeWarp.Nuru.Search to be installed.").ConfigureAwait(false);
      await terminal.WriteErrorLineAsync("Install with: dotnet tool install --global TimeWarp.Nuru.Search").ConfigureAwait(false);
      return 1;
    }

    if (!string.IsNullOrEmpty(commandOutput.Stderr))
      await terminal.WriteErrorLineAsync(commandOutput.Stderr.TrimEnd()).ConfigureAwait(false);
    if (!string.IsNullOrEmpty(commandOutput.Stdout))
      await terminal.WriteLineAsync(commandOutput.Stdout.TrimEnd()).ConfigureAwait(false);
    return commandOutput.ExitCode;
  }
}
