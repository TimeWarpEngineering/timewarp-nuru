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
//   re-chmodded because FileMode.Create keeps the prior mode.
// - Ignore patterns are wildcards (* any run, ? one character) converted to regexes once in the
//   constructor.
// - Add skips ignored commands and an exact repeat of the last entry, and trims to MaxHistorySize.
// - Load replaces the in-memory items, so calling it twice does not duplicate entries.
// - Save merges with the file as it is on disk (disk entries first, then new in-memory ones,
//   deduplicated by exact line, capped to MaxHistorySize) so a concurrent instance's entries are
//   not clobbered. IO and permission failures print a warning rather than throw.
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
    if (ShouldIgnore(command)) return;

    if (Items.Count > 0 && Items[^1] == command) return;

    Items.Add(command);

    while (Items.Count > ReplOptions.MaxHistorySize)
    {
      Items.RemoveAt(0);
    }
  }

  public void Clear()
  {
    Items.Clear();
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
    string historyPath = GetHistoryFilePath();
    if (!File.Exists(historyPath))
    {
      return;
    }

    Items.Clear();

    try
    {
      string[] lines = File.ReadAllLines(historyPath);
      foreach (string line in lines.TakeLast(ReplOptions.MaxHistorySize))
      {
        if (!string.IsNullOrWhiteSpace(line))
        {
          Items.Add(DecodeEntry(line));
        }
      }
    }
    catch (IOException ioException)
    {
      Terminal.WriteLine($"Warning: Could not load history from {historyPath}");
      Terminal.WriteLine($"  Reason: {ioException.Message}");
    }
    catch (UnauthorizedAccessException)
    {
      Terminal.WriteLine($"Warning: Permission denied loading history from {historyPath}");
      Terminal.WriteLine("  Set ReplOptions.HistoryFilePath to a writable location or disable with PersistHistory=false");
    }
  }

  public void Save()
  {
    string historyPath = GetHistoryFilePath();

    try
    {
      string? directory = Path.GetDirectoryName(historyPath);
      if (!string.IsNullOrEmpty(directory))
      {
        EnsureOwnerOnlyDirectory(directory);
      }

      List<string> merged = [];
      HashSet<string> seen = [with(StringComparer.Ordinal)];
      if (File.Exists(historyPath))
      {
        foreach (string record in File.ReadAllLines(historyPath))
        {
          string line = DecodeEntry(record);
          if (!string.IsNullOrWhiteSpace(line) && seen.Add(line))
          {
            merged.Add(line);
          }
        }
      }

      foreach (string item in Items)
      {
        if (!string.IsNullOrWhiteSpace(item) && seen.Add(item))
        {
          merged.Add(item);
        }
      }

      if (merged.Count > ReplOptions.MaxHistorySize)
      {
        merged.RemoveRange(0, merged.Count - ReplOptions.MaxHistorySize);
      }

      WriteOwnerOnlyLines(historyPath, merged);
    }
    catch (IOException ioException)
    {
      Terminal.WriteLine($"Warning: Could not save history to {historyPath}");
      Terminal.WriteLine($"  Reason: {ioException.Message}");
    }
    catch (UnauthorizedAccessException)
    {
      Terminal.WriteLine($"Warning: Permission denied saving history to {historyPath}");
      Terminal.WriteLine("  Set ReplOptions.HistoryFilePath to a writable location or disable with PersistHistory=false");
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

    EnsureOwnerOnlyDirectory(historyDir);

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

  private static void WriteOwnerOnlyLines(string historyPath, IEnumerable<string> lines)
  {
    FileStreamOptions fileStreamOptions = new()
    {
      Mode = FileMode.Create,
      Access = FileAccess.Write,
      Share = FileShare.None
    };

    if (!OperatingSystem.IsWindows())
    {
      fileStreamOptions.UnixCreateMode = OwnerOnlyUnixFileMode;
    }

    using (FileStream fileStream = new(historyPath, fileStreamOptions))
    using (StreamWriter streamWriter = new(fileStream))
    {
      foreach (string line in lines)
      {
        streamWriter.WriteLine(EncodeEntry(line));
      }
    }

    if (!OperatingSystem.IsWindows())
    {
      File.SetUnixFileMode(historyPath, OwnerOnlyUnixFileMode);
    }
  }
}
