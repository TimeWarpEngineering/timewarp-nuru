#region Purpose
// Where a served app's socket lives, and which build of the app a running server is.
#endregion

#region Design
// Per-user, never a TCP port: $XDG_RUNTIME_DIR/nuru on Linux with mode 0700 owned by the user,
// otherwise a 0700 directory under the temp path named for the user; %LOCALAPPDATA% on Windows, where
// AF_UNIX needs Windows 10 version 1803 or later and no directory check is made. The temp name is
// predictable, so an existing socket directory is trusted only when it is not a symlink and grants
// nothing to group or others, and another user's 0700 directory cannot be entered at all. The socket
// file is set to 0600 after bind. CheckSocketDirectory relies on mode alone proving ownership: a
// directory with no group or other bits that this process can enter belongs to the current user (or
// the process is root). EnsureSocketDirectory creates a missing directory as 0700 and tightens only the
// default directory, and only when the user owns it; any other unsafe directory fails. Socket paths are
// limited to about 104 bytes on macOS and 108 on Linux, so a long name falls back to a hash.
// The build id lets a client refuse a server started from another build
// of the same app: same name and version, same entry file, same entry and app assembly write times.
// Hash the sorted app-local assembly paths and UTC ticks to keep the id short on every call.
// Native and bundled apps with no local assemblies keep the entry-only id.
//
// Socket per build: the default socket name carries a short hash of the build id, so two
// builds of one app (a dnx package-cache copy and a global tool, or a local build beside the installed
// one) each get their own warm server instead of stopping each other's. A rebuilt app gets a new socket;
// the old build's server stops on its idle timeout. The 32-bit hash only separates builds; the build id
// itself is still checked on ping and on every call.
#endregion

namespace TimeWarp.Nuru.Daemon;

public static class NuruDaemonPaths
{
  private const int MaxSocketPathLength = 100;

  private const UnixFileMode OwnerOnlyUnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

  private const int BuildHashLength = 8;

  public static string GetDefaultSocketPath(string? appName) => GetDefaultSocketPath(appName, buildId: null);

  public static string GetDefaultSocketPath(string? appName, string? buildId)
  {
    string directory = GetDefaultSocketDirectory();
    string suffix = buildId is null ? "" : "-" + ShortHash(buildId, BuildHashLength);
    string path = Path.Combine(directory, GetSocketNameStem(appName) + suffix + ".sock");
    if (path.Length <= MaxSocketPathLength)
      return path;

    return Path.Combine(directory, GetHashedSocketNameStem(appName) + suffix + ".sock");
  }

  internal static IReadOnlyList<string> FindDefaultSocketPaths(string? appName)
  {
    string directory = GetDefaultSocketDirectory();
    if (!Directory.Exists(directory) || CheckSocketDirectory(Path.Combine(directory, "x.sock")) is not null)
      return [];

    string[] stems = [GetSocketNameStem(appName), GetHashedSocketNameStem(appName)];
    List<string> found = [];
    foreach (string path in Directory.EnumerateFiles(directory, "*.sock"))
    {
      string file = Path.GetFileNameWithoutExtension(path);
      foreach (string stem in stems)
      {
        if (file == stem || IsBuildSocketName(file, stem))
        {
          found.Add(path);
          break;
        }
      }
    }

    found.Sort(StringComparer.Ordinal);
    return found;
  }

  private static bool IsBuildSocketName(string file, string stem)
  {
    if (file.Length != stem.Length + 1 + BuildHashLength || !file.StartsWith(stem, StringComparison.Ordinal) || file[stem.Length] != '-')
      return false;

    foreach (char c in file.AsSpan(stem.Length + 1))
    {
      if (!char.IsAsciiHexDigitLower(c))
        return false;
    }

    return true;
  }

  private static string GetSocketNameStem(string? appName) => Sanitize(string.IsNullOrWhiteSpace(appName) ? "nuru-app" : appName);

  private static string GetHashedSocketNameStem(string? appName) => ShortHash(GetSocketNameStem(appName), 16);

  private static string ShortHash(string value, int length) =>
    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..length].ToLowerInvariant();

  public static string GetDefaultSocketDirectory()
  {
    if (OperatingSystem.IsWindows())
    {
      string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      return Path.Combine(localAppData, "TimeWarp.Nuru", "daemon");
    }

    string? runtimeDirectory = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
    if (!string.IsNullOrEmpty(runtimeDirectory) && Directory.Exists(runtimeDirectory))
      return Path.Combine(runtimeDirectory, "nuru");

    return Path.Combine(Path.GetTempPath(), "nuru-" + Sanitize(Environment.UserName));
  }

  public static void EnsureSocketDirectory(string socketPath)
  {
    ArgumentNullException.ThrowIfNull(socketPath);
    string? directory = Path.GetDirectoryName(socketPath);
    if (string.IsNullOrEmpty(directory))
      return;

    if (OperatingSystem.IsWindows())
    {
      Directory.CreateDirectory(directory);
      return;
    }

    if (!Directory.Exists(directory) && !File.Exists(directory))
      Directory.CreateDirectory(directory, OwnerOnlyUnixFileMode);

    if (CheckSocketDirectory(socketPath) is not { } problem)
      return;

    bool isDefault = string.Equals(
      Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)),
      Path.TrimEndingDirectorySeparator(GetDefaultSocketDirectory()),
      StringComparison.Ordinal);
    if (!isDefault || new DirectoryInfo(directory).LinkTarget is not null)
      throw new NuruDaemonException(problem);

    try
    {
      File.SetUnixFileMode(directory, OwnerOnlyUnixFileMode);
    }
    catch (UnauthorizedAccessException unauthorizedAccessException)
    {
      throw new NuruDaemonException(problem, unauthorizedAccessException);
    }

    if (CheckSocketDirectory(socketPath) is { } stillOpen)
      throw new NuruDaemonException(stillOpen);
  }

  public static string? CheckSocketDirectory(string socketPath)
  {
    ArgumentNullException.ThrowIfNull(socketPath);
    string? directory = Path.GetDirectoryName(socketPath);
    if (OperatingSystem.IsWindows() || string.IsNullOrEmpty(directory))
      return null;

    DirectoryInfo directoryInfo = new(directory);
    if (directoryInfo.LinkTarget is not null)
      return $"Error: the socket directory {directory} is a symlink; use a real directory only you can access.";

    if (!directoryInfo.Exists)
      return File.Exists(directory) ? $"Error: the socket directory {directory} is not a directory." : null;

    UnixFileMode openUnixFileMode = directoryInfo.UnixFileMode & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
      | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute);
    return openUnixFileMode == UnixFileMode.None
      ? null
      : $"Error: the socket directory {directory} can be used by other users; it must be mode 0700 and owned by you.";
  }

  internal static void RestrictSocketFile(string socketPath)
  {
    if (!OperatingSystem.IsWindows())
      File.SetUnixFileMode(socketPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
  }

  public static string GetBuildId(NuruApp nuruApp) => GetBuild(nuruApp).Id;

  internal static NuruDaemonBuild GetBuild(NuruApp nuruApp)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;
    string entry = GetEntryPath() ?? "";
    DateTime? written = entry.Length > 0 && File.Exists(entry) ? File.GetLastWriteTimeUtc(entry) : null;
    long ticks = written?.Ticks ?? 0;
    string id = string.Join('|', catalogCapabilitiesResponse.Name, catalogCapabilitiesResponse.Version, entry, ticks.ToString(CultureInfo.InvariantCulture));
    id = IncludeAppAssemblies(id);
    string writeTime = written?.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? "";
    return new NuruDaemonBuild(id, catalogCapabilitiesResponse.Version, entry, writeTime);
  }

  private static string IncludeAppAssemblies(string id)
  {
    if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is not string assemblies || assemblies.Length == 0)
      return id;

    string directory = AppContext.BaseDirectory;
    if (!Path.EndsInDirectorySeparator(directory))
      directory += Path.DirectorySeparatorChar;

    StringComparison stringComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    StringBuilder manifestStringBuilder = new();
    foreach (string path in assemblies.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
      .Where(path => path.StartsWith(directory, stringComparison)).Order(StringComparer.Ordinal))
    {
      manifestStringBuilder.Append(path).Append('\0')
        .Append(File.GetLastWriteTimeUtc(path).Ticks.ToString(CultureInfo.InvariantCulture)).Append('\0');
    }

    return manifestStringBuilder.Length == 0 ? id : id + "|" + ShortHash(manifestStringBuilder.ToString(), 32);
  }

  internal static string DescribeBuild(string version, string entryPath, string writeTime, string buildId)
  {
    if (string.IsNullOrEmpty(entryPath))
      return string.IsNullOrEmpty(buildId) ? "unknown build" : buildId;

    string when = string.IsNullOrEmpty(writeTime) ? "" : $", written {writeTime}";
    return $"version {version} at {entryPath}{when}";
  }

  internal static string? GetEntryPath()
  {
    string? processPath = Environment.ProcessPath;
    if (processPath is not null && !IsDotNetHost(processPath))
      return processPath;

    string[] commandLine = Environment.GetCommandLineArgs();
    return commandLine.Length > 0 && File.Exists(commandLine[0]) ? Path.GetFullPath(commandLine[0]) : processPath;
  }

  internal static bool IsDotNetHost(string processPath)
  {
    string fileName = Path.GetFileNameWithoutExtension(processPath);
    return string.Equals(fileName, "dotnet", StringComparison.OrdinalIgnoreCase);
  }

  private static string Sanitize(string value)
  {
    StringBuilder stringBuilder = new(value.Length);
    foreach (char c in value)
      stringBuilder.Append(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_');
    return stringBuilder.ToString();
  }
}

internal sealed record NuruDaemonBuild(string Id, string Version, string EntryPath, string WriteTime)
{
  public string Describe() => NuruDaemonPaths.DescribeBuild(Version, EntryPath, WriteTime, Id);
}
