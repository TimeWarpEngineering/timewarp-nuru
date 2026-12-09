#region Purpose
// Detects the effective application name so REPL history and shell completion name things consistently.
#endregion

#region Design
// Used by REPL history and shell completion so both name the app the same way.
// Detection order: process file name, entry assembly name, process name; none found throws
// InvalidOperationException. The process file name is skipped when it is the dotnet host ("dotnet"),
// which is what ProcessPath and ProcessName report for `dotnet myapp.dll`, so the entry assembly name
// supplies the real app name. The process name is a last resort and may still be the dotnet host.
#endregion

namespace TimeWarp.Nuru;

internal static class AppNameDetector
{
  public static string GetEffectiveAppName()
  {
    string? processPath = Environment.ProcessPath;
    if (processPath is not null)
    {
      string fileName = Path.GetFileNameWithoutExtension(processPath);
      if (!string.IsNullOrEmpty(fileName) && !IsDotnetHost(fileName))
        return fileName;
    }

    string? assemblyName = Assembly.GetEntryAssembly()?.GetName().Name;
    if (!string.IsNullOrEmpty(assemblyName))
      return assemblyName;

    using Process currentProcess = Process.GetCurrentProcess();
    if (!string.IsNullOrEmpty(currentProcess.ProcessName))
      return currentProcess.ProcessName;

    throw new InvalidOperationException
    (
      "Could not determine application name through any detection method. " +
      "This indicates an unusual hosting environment or process configuration that restricts access to process and assembly information."
    );
  }

  private static bool IsDotnetHost(string fileName) =>
    string.Equals(fileName, "dotnet", StringComparison.OrdinalIgnoreCase);
}
