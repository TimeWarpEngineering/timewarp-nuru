#region Purpose
// Command history for REPL sessions: in-memory list, owner-only persistence, ignore patterns, and
// deduplication.
#endregion

#region Design
// Ordinary legacy lines stay readable. A record separator marks percent-escaped multiline
// entries and entries beginning with the marker itself.
// - History directories (~/.nuru and ~/.nuru/history) are private: 0700 on Unix, and files are
//   0600. Windows relies on user-profile ACLs. Directory.CreateDirectory(path, mode) only applies
//   the mode to the leaf, so missing ancestors are created one by one. An existing file is
//   restricted before appending.
// - Ignore patterns are wildcards (* any run, ? one character) converted to regexes once in the
//   constructor.
// - Only the in-memory list skips consecutive repeats. Another session may have cleared or
//   appended to the shared file since this session last accepted a command.
// - Add persists before execution. Clear deletes the file. Disposal never replays stale entries.
// - Load keeps the newest occurrence of each command and atomically replaces a trimmed file.
//   A per-user mutex across terminal sessions serializes appends and clears with the whole read/replace operation.
//   An abandoned mutex grants ownership to the next waiter after a process dies.
//   Append checks the final byte because an interrupted write may lack its newline.
// - The default path is per app: ~/.nuru/history/<app name>, unless HistoryFilePath is set.
#endregion

namespace TimeWarp.Nuru;

internal sealed class ReplHistory
{
  private const UnixFileMode OwnerOnlyDirectoryUnixFileMode =
    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

  private const UnixFileMode OwnerOnlyUnixFileMode =
    UnixFileMode.UserRead | UnixFileMode.UserWrite;

  private readonly List<string> Items = [];
  private readonly ReplOptions ReplOptions;
  private readonly ITerminal Terminal;
  private readonly List<Regex> CompiledIgnorePatterns = [];

  public int Count => Items.Count;

  public IReadOnlyList<string> AsReadOnly => Items.AsReadOnly();

  public string this[int index] => Items[index];

  internal ReplHistory(ReplOptions replOptions, ITerminal terminal)
  {
    ReplOptions = replOptions ?? throw new ArgumentNullException(nameof(replOptions));
    Terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));

    if (replOptions.HistoryIgnorePatterns is not null)
    {
      foreach (string pattern in replOptions.HistoryIgnorePatterns)
      {
        if (!string.IsNullOrEmpty(pattern))
        {
          string regexPattern = "^" + Regex.Escape(pattern)
            .Replace("\\*", ".*", StringComparison.Ordinal)
            .Replace("\\?", ".", StringComparison.Ordinal)
            + "$";

          CompiledIgnorePatterns.Add(
            new Regex(regexPattern, RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline)
          );
        }
      }
    }
  }

  public void Add(string command)
  {
    if (ReplOptions.MaxHistorySize <= 0 || ShouldIgnore(command)) return;

    if (Items.Count == 0 || Items[^1] != command)
    {
      Items.Add(command);
      while (Items.Count > ReplOptions.MaxHistorySize)
      {
        Items.RemoveAt(0);
      }
    }

    WithHistoryFile("append to", path =>
    {
      string? directory = Path.GetDirectoryName(path);
      if (!string.IsNullOrEmpty(directory)) EnsureOwnerOnlyDirectory(directory);

      using FileStream fileStream = OpenOwnerOnly(path, FileMode.OpenOrCreate);
      if (fileStream.Length > 0) fileStream.Seek(-1, SeekOrigin.End);
      bool needsSeparator = fileStream.Length > 0 && fileStream.ReadByte() != '\n';
      using StreamWriter streamWriter = new(fileStream);
      if (needsSeparator) streamWriter.WriteLine();
      streamWriter.WriteLine(EncodeEntry(command));
    });
  }

  public void Clear()
  {
    Items.Clear();
    WithHistoryFile("delete", path =>
    {
      if (File.Exists(path)) File.Delete(path);
    });
  }

  public bool ShouldIgnore(string command)
  {
    foreach (Regex regex in CompiledIgnorePatterns)
    {
      if (regex.IsMatch(command))
        return true;
    }

    return false;
  }

  public void Load()
  {
    WithHistoryFile("load", path =>
    {
      Items.Clear();
      if (!File.Exists(path)) return;

      string[] lines = File.ReadAllLines(path);
      HashSet<string> seen = [with(StringComparer.Ordinal)];
      for (int i = lines.Length - 1; i >= 0 && Items.Count < ReplOptions.MaxHistorySize; i--)
      {
        string entry = DecodeEntry(lines[i]);
        if (!string.IsNullOrWhiteSpace(entry) && seen.Add(entry))
          Items.Add(entry);
      }

      Items.Reverse();
      if (Items.Count != lines.Length) ReplaceHistory(path);
    });
  }

  private void ReplaceHistory(string path)
  {
    string temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
    try
    {
      using (FileStream fileStream = OpenOwnerOnly(temporaryPath, FileMode.CreateNew))
      using (StreamWriter streamWriter = new(fileStream))
      {
        foreach (string item in Items) streamWriter.WriteLine(EncodeEntry(item));
      }

      File.Move(temporaryPath, path, overwrite: true);
    }
    finally
    {
      File.Delete(temporaryPath);
    }
  }

  internal static Mutex CreateHistoryMutex() =>
    new(false, "TimeWarp.Nuru.History", new NamedWaitHandleOptions
    {
      CurrentUserOnly = true,
      CurrentSessionOnly = false
    });

  private void WithHistoryFile(string operation, Action<string> action)
  {
    if (!ReplOptions.PersistHistory) return;

    string path = GetHistoryFilePath();
    try
    {
      using Mutex mutex = CreateHistoryMutex();
      try
      {
        mutex.WaitOne();
      }
      catch (AbandonedMutexException)
      {
      }

      try
      {
        action(path);
      }
      finally
      {
        mutex.ReleaseMutex();
      }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      Terminal.WriteLine($"Warning: Could not {operation} history file {path}");
      Terminal.WriteLine($"  Reason: {exception.Message}");
    }
  }

  private string GetHistoryFilePath()
  {
    if (!string.IsNullOrEmpty(ReplOptions.HistoryFilePath))
    {
      return ReplOptions.HistoryFilePath;
    }

    string nuruDir = Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
      ".nuru"
    );
    string historyDir = Path.Combine(nuruDir, "history");

    string appName = AppNameDetector.GetEffectiveAppName();
    return Path.Combine(historyDir, appName);
  }

  private static void EnsureOwnerOnlyDirectory(string directory)
  {
    if (Directory.Exists(directory))
    {
      return;
    }

    if (OperatingSystem.IsWindows())
    {
      Directory.CreateDirectory(directory);
      return;
    }

    string? parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(directory));
    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
    {
      EnsureOwnerOnlyDirectory(parent);
    }

    Directory.CreateDirectory(directory, OwnerOnlyDirectoryUnixFileMode);
  }

  private const string EscapedEntry = "\u001eNuru:";

  private static string EncodeEntry(string entry) =>
    entry.AsSpan().IndexOfAny('\r', '\n') >= 0 || entry.StartsWith(EscapedEntry, StringComparison.Ordinal)
      ? EscapedEntry + Uri.EscapeDataString(entry)
      : entry;

  private static string DecodeEntry(string record) =>
    record.StartsWith(EscapedEntry, StringComparison.Ordinal)
      ? Uri.UnescapeDataString(record[EscapedEntry.Length..])
      : record;

  private static FileStream OpenOwnerOnly(string path, FileMode fileMode)
  {
    FileStreamOptions fileStreamOptions = new()
    {
      Mode = fileMode,
      Access = FileAccess.ReadWrite,
      Share = FileShare.None
    };

    if (!OperatingSystem.IsWindows())
    {
      fileStreamOptions.UnixCreateMode = OwnerOnlyUnixFileMode;
      if (fileMode == FileMode.OpenOrCreate && File.Exists(path))
        File.SetUnixFileMode(path, OwnerOnlyUnixFileMode);
    }

    return new FileStream(path, fileStreamOptions);
  }
}
