#region Purpose
// Nuru's own `dev doctor` check (kanban task 611): runfile cache entries built before the
// newest change under source/timewarp-nuru-analyzers/ are stale.
#endregion
#region Design
// The .NET runfile cache skips a rebuild when the runfile's own inputs did not change, so a
// test runfile keeps the generated code of an older source generator and gives false results
// (see .agent/local/nuru-specific.md, "Runfile Cache"). An entry's build time is the write time
// of its build-success.cache; an entry without one never built and is ignored. Any entry older
// than the newest analyzer source warns, since the cache is shared across repos and cannot be
// told apart by name, and clearing it costs only a rebuild.
//
// The cache folder is <LocalApplicationData>/dotnet/runfile (~/.local/share/dotnet/runfile on
// Linux) or <temp>/dotnet/runfile; every one that exists is read. The fix is Local:
// `ganda runfile cache --clear` when ganda is on PATH. Without ganda there is no fix to run and
// the remedy is printed. Constructor parameters let tests point at temp folders and a fake
// ganda lookup.
#endregion

namespace DevCli;

/// <summary>Runfile cache entries built before the newest analyzer source change.</summary>
/// <param name="cacheDirectories">Runfile cache folders to read; null uses this machine's.</param>
/// <param name="findGanda">Finds ganda's path; null searches PATH.</param>
internal sealed class RunfileCacheDoctorCheck
(
  IReadOnlyList<string>? cacheDirectories = null,
  Func<string?>? findGanda = null
) : IDevDoctorCheck
{
  /// <summary>The analyzer source folder, relative to the repo root.</summary>
  public const string AnalyzerDirectory = "source/timewarp-nuru-analyzers";

  /// <summary>The command that clears the cache.</summary>
  public const string ClearCommand = "ganda runfile cache --clear";

  private readonly IReadOnlyList<string> CacheDirectories = cacheDirectories ?? DefaultCacheDirectories();
  private readonly Func<string?> FindGanda = findGanda ?? (() => DevDoctorPath.Find("ganda"));

  public string Name => "runfile-cache";

  public string Area => "cache";

  /// <summary>The runfile cache folders the .NET SDK may use on this machine.</summary>
  public static IReadOnlyList<string> DefaultCacheDirectories() =>
  [
    .. new[]
    {
      Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "dotnet", "runfile"),
      Path.Combine(Path.GetTempPath(), "dotnet", "runfile")
    }.Distinct(StringComparer.Ordinal)
  ];

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    FileInfo? newestSource = DevDoctorPath.NewestFile(Path.Combine(devDoctorContext.RepoRoot, AnalyzerDirectory));
    if (newestSource is null)
    {
      return ValueTask.FromResult(DevDoctorCheckResult.Pass($"no {AnalyzerDirectory} sources"));
    }

    List<DateTime> buildTimes =
    [
      .. CacheDirectories
        .Where(Directory.Exists)
        .SelectMany(Directory.EnumerateDirectories)
        .Select(entry => Path.Combine(entry, "build-success.cache"))
        .Where(File.Exists)
        .Select(File.GetLastWriteTimeUtc)
    ];
    int stale = buildTimes.Count(buildTime => buildTime < newestSource.LastWriteTimeUtc);
    if (stale == 0)
    {
      return ValueTask.FromResult(DevDoctorCheckResult.Pass($"{buildTimes.Count} runfile cache entries, none built before the last analyzer change"));
    }

    string relative = DevDoctorPath.Relative(devDoctorContext.RepoRoot, newestSource.FullName);
    DevDoctorFix devDoctorFix = FindGanda() is null ? DevDoctorFix.None : DevDoctorFix.Local;
    return ValueTask.FromResult
    (
      DevDoctorCheckResult.Warn($"{stale} of {buildTimes.Count} runfile cache entries were built before {relative} changed", ClearCommand, devDoctorFix)
    );
  }

  public async ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    string? ganda = FindGanda();
    if (ganda is null)
    {
      return DevDoctorFixOutcome.Failed("ganda is not on PATH");
    }

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync(ganda, ["runfile", "cache", "--clear", "--quiet"], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    return commandOutput is { ExitCode: 0 }
      ? DevDoctorFixOutcome.Done($"ran {ClearCommand}")
      : DevDoctorFixOutcome.Failed($"{ClearCommand} failed: {(commandOutput is null ? "could not start ganda" : DevDoctorPath.FirstLine(commandOutput))}");
  }
}
