#region Purpose
// Runs the `dev doctor` checks, applies --fix, and prints the table or the --json report
// (kanban task 611).
#endregion
#region Design
// Takes the check list as a parameter so tests drive it with fake checks; DoctorCommand passes
// DevDoctorChecks.All(). Checks run in order, one at a time; every check runs even after one
// fails, so one run shows every problem.
//
// Selection: --only and --skip take comma-separated values; each matches a check's area or its
// name, case-insensitively. --only keeps the matches, then --skip drops its matches. A value that
// matches no check is an error (exit 1, nothing run): a typo silently running nothing would
// read as a clean bill of health.
//
// --fix: after a check that did not pass and whose result is marked DevDoctorFix.Local, the
// runner calls FixAsync, then runs the check again; the entry shows the new status and what
// the fix did. A NeedsHuman or None remedy is printed and never run. A check or a fix that
// throws (other than cancellation) is reported, not propagated.
//
// Output: without --json, one line per check as it finishes (status, area, name, detail), the
// remedy on the next line, and a passed/warned/failed summary. With --json, nothing but one
// DevDoctorReport written through DevCliJsonContext, so the AOT dev CLI stays reflection-free.
// Exit code: 1 when any check fails (after fixes) or the selection is invalid; warnings do not
// fail.
#endregion

namespace DevCli;

/// <summary>The route options of one <c>dev doctor</c> run.</summary>
/// <param name="Fix"><c>--fix</c>: run Local fixes and check again.</param>
/// <param name="Json"><c>--json</c>: print one report and no table.</param>
/// <param name="Only"><c>--only</c>: areas or check names to keep.</param>
/// <param name="Skip"><c>--skip</c>: areas or check names to drop.</param>
internal sealed record DevDoctorOptions
(
  bool Fix = false,
  bool Json = false,
  IReadOnlyList<string>? Only = null,
  IReadOnlyList<string>? Skip = null
)
{
  /// <summary>Splits a comma-separated option value; null or blank gives null.</summary>
  public static IReadOnlyList<string>? SplitList(string? value)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    return [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
  }
}

/// <summary>Runs <see cref="IDevDoctorCheck"/>s and prints the table or the JSON report.</summary>
internal static class DevDoctorRunner
{
  /// <summary>The start of the summary line of a table run.</summary>
  public const string SummaryPrefix = "dev doctor:";

  /// <summary>
  /// Selects from <paramref name="checks"/> by <see cref="DevDoctorOptions.Only"/> and
  /// <see cref="DevDoctorOptions.Skip"/>, runs them in order with <paramref name="devDoctorContext"/>,
  /// applies Local fixes when <see cref="DevDoctorOptions.Fix"/> is set, and prints the result.
  /// </summary>
  public static async Task<DevDoctorReport> RunAsync
  (
    IReadOnlyList<IDevDoctorCheck> checks,
    DevDoctorContext devDoctorContext,
    DevDoctorOptions devDoctorOptions,
    ITerminal terminal,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(checks);
    ArgumentNullException.ThrowIfNull(devDoctorContext);
    ArgumentNullException.ThrowIfNull(devDoctorOptions);
    ArgumentNullException.ThrowIfNull(terminal);

    string? error = TrySelect(checks, devDoctorOptions.Only, devDoctorOptions.Skip, out IReadOnlyList<IDevDoctorCheck> selected);
    if (error is not null)
    {
      DevDoctorReport errorDevDoctorReport = new() { Error = error };
      if (devDoctorOptions.Json)
      {
        WriteJson(errorDevDoctorReport, terminal);
      }
      else
      {
        terminal.WriteErrorLine(error.Red());
      }

      return errorDevDoctorReport;
    }

    int areaWidth = selected.Count == 0 ? 0 : selected.Max(check => check.Area.Length);
    int nameWidth = selected.Count == 0 ? 0 : selected.Max(check => check.Name.Length);
    List<DevDoctorReportEntry> entries = [];
    foreach (IDevDoctorCheck devDoctorCheck in selected)
    {
      DevDoctorCheckResult devDoctorCheckResult = await RunOneAsync(devDoctorCheck, devDoctorContext, cancellationToken).ConfigureAwait(false);
      bool fixAttempted = false;
      string? fixDetail = null;
      if (devDoctorOptions.Fix && devDoctorCheckResult.DevDoctorStatus != DevDoctorStatus.Pass && devDoctorCheckResult.DevDoctorFix == DevDoctorFix.Local)
      {
        if (!devDoctorOptions.Json)
        {
          terminal.WriteLine($"fixing {devDoctorCheck.Name}: {devDoctorCheckResult.Remedy}");
        }

        DevDoctorFixOutcome devDoctorFixOutcome = await FixOneAsync(devDoctorCheck, devDoctorContext, cancellationToken).ConfigureAwait(false);
        fixAttempted = true;
        fixDetail = devDoctorFixOutcome.Detail;
        devDoctorCheckResult = await RunOneAsync(devDoctorCheck, devDoctorContext, cancellationToken).ConfigureAwait(false);
      }

      DevDoctorReportEntry devDoctorReportEntry = new()
      {
        Name = devDoctorCheck.Name,
        Area = devDoctorCheck.Area,
        Status = DevDoctorReportEntry.StatusText(devDoctorCheckResult.DevDoctorStatus),
        Detail = devDoctorCheckResult.Detail,
        Remedy = devDoctorCheckResult.DevDoctorStatus == DevDoctorStatus.Pass ? null : devDoctorCheckResult.Remedy,
        Fix = DevDoctorReportEntry.FixText(devDoctorCheckResult.DevDoctorStatus == DevDoctorStatus.Pass ? DevDoctorFix.None : devDoctorCheckResult.DevDoctorFix),
        FixAttempted = fixAttempted,
        FixDetail = fixDetail
      };
      entries.Add(devDoctorReportEntry);

      if (!devDoctorOptions.Json)
      {
        WriteEntry(devDoctorReportEntry, devDoctorCheckResult, areaWidth, nameWidth, devDoctorOptions.Fix, terminal);
      }
    }

    DevDoctorReport devDoctorReport = new()
    {
      Passed = entries.Count(entry => entry.Status == "pass"),
      Warned = entries.Count(entry => entry.Status == "warn"),
      Failed = entries.Count(entry => entry.Status == "fail"),
      Checks = entries
    };

    if (devDoctorOptions.Json)
    {
      WriteJson(devDoctorReport, terminal);
    }
    else
    {
      WriteSummary(devDoctorReport, devDoctorOptions.Fix, terminal);
    }

    return devDoctorReport;
  }

  /// <summary>
  /// Keeps the checks <paramref name="only"/> matches (all when null), then drops the ones
  /// <paramref name="skip"/> matches. A value matches a check's area or name, case-insensitively.
  /// Returns an error message when a value matches no check, otherwise null.
  /// </summary>
  public static string? TrySelect
  (
    IReadOnlyList<IDevDoctorCheck> checks,
    IReadOnlyList<string>? only,
    IReadOnlyList<string>? skip,
    out IReadOnlyList<IDevDoctorCheck> selected
  )
  {
    ArgumentNullException.ThrowIfNull(checks);

    selected = [];
    List<string> unknown =
    [
      .. (only ?? []).Concat(skip ?? [])
        .Where(value => !checks.Any(check => Matches(check, value)))
        .Distinct(StringComparer.OrdinalIgnoreCase)
    ];
    if (unknown.Count > 0)
    {
      string areas = string.Join(", ", checks.Select(check => check.Area).Distinct(StringComparer.OrdinalIgnoreCase));
      return $"dev doctor has no area or check named {string.Join(", ", unknown)}; areas: {(areas.Length == 0 ? "none" : areas)}";
    }

    selected =
    [
      .. checks
        .Where
        (
          check =>
            (only?.Any(value => Matches(check, value)) ?? true) &&
            !(skip?.Any(value => Matches(check, value)) ?? false)
        )
    ];
    return null;
  }

  private static bool Matches(IDevDoctorCheck devDoctorCheck, string value) =>
    string.Equals(devDoctorCheck.Area, value, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(devDoctorCheck.Name, value, StringComparison.OrdinalIgnoreCase);

  private static async Task<DevDoctorCheckResult> RunOneAsync
  (
    IDevDoctorCheck devDoctorCheck,
    DevDoctorContext devDoctorContext,
    CancellationToken cancellationToken
  )
  {
    try
    {
      return await devDoctorCheck.RunAsync(devDoctorContext, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      return DevDoctorCheckResult.Fail($"check threw {exception.GetType().Name}: {exception.Message}", "report this check's failure to its owner");
    }
  }

  private static async Task<DevDoctorFixOutcome> FixOneAsync
  (
    IDevDoctorCheck devDoctorCheck,
    DevDoctorContext devDoctorContext,
    CancellationToken cancellationToken
  )
  {
    try
    {
      return await devDoctorCheck.FixAsync(devDoctorContext, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      return DevDoctorFixOutcome.Failed($"fix threw {exception.GetType().Name}: {exception.Message}");
    }
  }

  private static void WriteEntry
  (
    DevDoctorReportEntry devDoctorReportEntry,
    DevDoctorCheckResult devDoctorCheckResult,
    int areaWidth,
    int nameWidth,
    bool fix,
    ITerminal terminal
  )
  {
    string status = devDoctorReportEntry.Status.ToUpperInvariant();
    string line = $"{status,-4}  {devDoctorReportEntry.Area.PadRight(areaWidth)}  {devDoctorReportEntry.Name.PadRight(nameWidth)}  {devDoctorReportEntry.Detail}";
    terminal.WriteLine
    (
      devDoctorCheckResult.DevDoctorStatus switch
      {
        DevDoctorStatus.Pass => line.Green(),
        DevDoctorStatus.Warn => line.Yellow(),
        _ => line.Red()
      }
    );

    string indent = new(' ', 6);
    if (devDoctorReportEntry.FixAttempted)
    {
      terminal.WriteLine($"{indent}fix: {devDoctorReportEntry.FixDetail}");
    }

    if (devDoctorReportEntry.Remedy is not null)
    {
      string note = devDoctorCheckResult.DevDoctorFix switch
      {
        DevDoctorFix.Local when fix => "--fix ran this and it did not clear the problem",
        DevDoctorFix.Local => "dev doctor --fix runs this",
        DevDoctorFix.NeedsHuman => "run it yourself; --fix does not",
        _ => "no automatic fix"
      };
      terminal.WriteLine($"{indent}remedy: {devDoctorReportEntry.Remedy}  ({note})");
    }
  }

  private static void WriteSummary(DevDoctorReport devDoctorReport, bool fix, ITerminal terminal)
  {
    string summary = $"{SummaryPrefix} {devDoctorReport.Passed} passed, {devDoctorReport.Warned} warned, {devDoctorReport.Failed} failed";
    if (devDoctorReport.Failed > 0)
    {
      terminal.WriteLine(summary.Red());
    }
    else
    {
      terminal.WriteLine(devDoctorReport.Warned > 0 ? summary.Yellow() : summary.Green());
    }

    if (!fix && devDoctorReport.Checks.Any(entry => entry.Fix == "local"))
    {
      terminal.WriteLine("Run dev doctor --fix to apply the fixes marked \"dev doctor --fix runs this\".");
    }
  }

  private static void WriteJson(DevDoctorReport devDoctorReport, ITerminal terminal) =>
    terminal.WriteLine(System.Text.Json.JsonSerializer.Serialize(devDoctorReport, DevCliJsonContext.Default.DevDoctorReport));
}
