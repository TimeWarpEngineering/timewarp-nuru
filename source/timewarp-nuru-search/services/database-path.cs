#region Purpose
// Resolves the location of the search index database under `~/.nuru` and secures it to the owner.
#endregion

#region Design
// The index lives in ~/.nuru, a directory shared with other per-user state such as REPL history, so
// it is created owner-only as a 0700 directory and 0600 file on Unix; Windows relies on the user-profile
// ACLs. The empty file is created here, not by SQLite, because SQLite would apply the process umask;
// creating it first is what pins the mode. Modes are set at creation only and never tightened
// afterward. EnsureIndexPath is internal and takes the directory so tests never touch the real home.
#endregion

namespace TimeWarp.Nuru.Search.Services;

public static class DatabasePath
{
  private const string NuruDirectoryName = ".nuru";
  private const string IndexFileName = "index.db";

  private const UnixFileMode OwnerOnlyDirectoryUnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
  private const UnixFileMode OwnerOnlyUnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

  public static string GetIndexPath()
  {
    string homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    return EnsureIndexPath(Path.Combine(homeDir, NuruDirectoryName));
  }

  internal static string EnsureIndexPath(string nuruDirectory)
  {
    ArgumentException.ThrowIfNullOrEmpty(nuruDirectory);

    if (!Directory.Exists(nuruDirectory))
    {
      if (OperatingSystem.IsWindows())
      {
        Directory.CreateDirectory(nuruDirectory);
      }
      else
      {
        Directory.CreateDirectory(nuruDirectory, OwnerOnlyDirectoryUnixFileMode);
      }
    }

    string indexPath = Path.Combine(nuruDirectory, IndexFileName);

    if (!File.Exists(indexPath))
    {
      FileStreamOptions fileStreamOptions = new()
      {
        Mode = FileMode.OpenOrCreate,
        Access = FileAccess.Write,
        Share = FileShare.ReadWrite
      };

      if (!OperatingSystem.IsWindows())
      {
        fileStreamOptions.UnixCreateMode = OwnerOnlyUnixFileMode;
      }

      using FileStream fileStream = new(indexPath, fileStreamOptions);
    }

    return indexPath;
  }
}
