#region Purpose
// Best-effort cleanup of the previous Windows executable after a successful
// in-place replace (dev self-install leaves dev.exe.old; 470 M41).
#endregion
#region Design
// Windows allows renaming a running exe; publish then writes the new binary
// to the original path. The .old file is no longer needed after success and
// should be deleted when the OS will allow it. Delete failures (brief lock)
// are non-fatal — next self-install already deletes leftover .old as a
// pre-step. Kept free of NuruRoute/endpoint types so unit tests can compile
// this file without DiscoverEndpoints collisions.
#endregion

namespace DevCli;

internal static class WindowsExeReplace
{
  public static bool TryDeleteOldExecutable(string oldExe, ITerminal? terminal = null)
  {
    ArgumentNullException.ThrowIfNull(oldExe);

    if (!File.Exists(oldExe))
    {
      return true;
    }

    try
    {
      File.Delete(oldExe);
      return !File.Exists(oldExe);
    }
    catch (IOException ioException)
    {
      terminal?.WriteLine($"WARNING: Could not delete {oldExe}: {ioException.Message}");
      return false;
    }
    catch (UnauthorizedAccessException unauthorizedAccessException)
    {
      terminal?.WriteLine($"WARNING: Could not delete {oldExe}: {unauthorizedAccessException.Message}");
      return false;
    }
  }
}

