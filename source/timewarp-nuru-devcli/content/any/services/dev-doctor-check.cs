#region Purpose
// The extension point for `dev doctor` (kanban task 611): one check of the machine or the
// checkout, the status it reports, and the fix it may offer.
#endregion
#region Design
// `dev doctor` answers "can this machine and this checkout build, test and release this
// repo?". `dev audit` checks tracked content and its fixes are commits; a doctor fix never
// changes a tracked file.
//
// A result carries a status (pass, warn, fail), a one-line detail and, when not a pass, the
// remedy command. DevDoctorFix says who runs that remedy:
// - Local: cheap, reversible, touches no tracked file. `dev doctor --fix` calls FixAsync and
//   runs the check again.
// - NeedsHuman: a remedy --fix does not run: it needs sudo (`apt install clang`), an
//   interactive login (`gh auth login`), or an edit to a tracked file (a checkout nuget.config
//   whose <clear /> drops the feed). --fix prints it and never runs it.
// - None: no command fixes it from here (not a git work tree).
//
// FixAsync has a default body that reports "no automatic fix", so a check with no Local
// remedy implements only Name, Area and RunAsync. The runner calls FixAsync only for a
// result marked Local.
#endregion

namespace DevCli;

/// <summary>Status of one <c>dev doctor</c> check. Only <see cref="Fail"/> fails the run.</summary>
internal enum DevDoctorStatus
{
  /// <summary>The requirement is met.</summary>
  Pass,

  /// <summary>Something is off but the repo can still build and test.</summary>
  Warn,

  /// <summary>The repo cannot build, test or release on this machine until this is fixed.</summary>
  Fail
}

/// <summary>Who runs the remedy of a check that did not pass.</summary>
internal enum DevDoctorFix
{
  /// <summary>No command fixes it from here; the remedy is advice.</summary>
  None,

  /// <summary>Local, cheap and reversible, touches no tracked file: <c>dev doctor --fix</c> runs it.</summary>
  Local,

  /// <summary>Needs sudo, an interactive login, or a tracked-file edit: printed, never run.</summary>
  NeedsHuman
}

/// <summary>
/// One machine or checkout check that <c>dev doctor</c> runs.
/// </summary>
internal interface IDevDoctorCheck
{
  /// <summary>Short name printed on the check's line; <c>--only</c> and <c>--skip</c> also match it.</summary>
  string Name { get; }

  /// <summary>The area <c>--only</c> and <c>--skip</c> select by, such as <c>dotnet</c> or <c>tools</c>.</summary>
  string Area { get; }

  /// <summary>Runs the check. Make no network call.</summary>
  ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken);

  /// <summary>
  /// Applies the <see cref="DevDoctorFix.Local"/> remedy. Called by <c>dev doctor --fix</c> only for a
  /// result marked Local; the check then runs again.
  /// </summary>
  ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken) =>
    ValueTask.FromResult(DevDoctorFixOutcome.NoFixDevDoctorFixOutcome);
}

/// <summary>
/// The result of one <see cref="IDevDoctorCheck"/> run.
/// </summary>
/// <param name="DevDoctorStatus">Pass, warn or fail.</param>
/// <param name="Detail">One line saying what was found.</param>
/// <param name="Remedy">The command that fixes it; null on a pass.</param>
/// <param name="DevDoctorFix">Who runs <paramref name="Remedy"/>.</param>
internal readonly record struct DevDoctorCheckResult
(
  DevDoctorStatus DevDoctorStatus,
  string Detail,
  string? Remedy = null,
  DevDoctorFix DevDoctorFix = DevDoctorFix.None
)
{
  /// <summary>The requirement is met.</summary>
  public static DevDoctorCheckResult Pass(string detail) => new(DevDoctorStatus.Pass, detail);

  /// <summary>Something is off but does not fail the run.</summary>
  public static DevDoctorCheckResult Warn(string detail, string remedy, DevDoctorFix devDoctorFix = DevDoctorFix.None) =>
    new(DevDoctorStatus.Warn, detail, remedy, devDoctorFix);

  /// <summary>The requirement is not met; <c>dev doctor</c> exits 1.</summary>
  public static DevDoctorCheckResult Fail(string detail, string remedy, DevDoctorFix devDoctorFix = DevDoctorFix.None) =>
    new(DevDoctorStatus.Fail, detail, remedy, devDoctorFix);
}

/// <summary>What one <see cref="IDevDoctorCheck.FixAsync"/> call did.</summary>
/// <param name="Succeeded">True when the fix command ran and exited 0.</param>
/// <param name="Detail">One line: what ran, or why it did not work.</param>
internal readonly record struct DevDoctorFixOutcome(bool Succeeded, string Detail)
{
  /// <summary>Returned by a check that has no <see cref="DevDoctorFix.Local"/> remedy.</summary>
  public static DevDoctorFixOutcome NoFixDevDoctorFixOutcome => new(false, "this check has no automatic fix");

  /// <summary>The fix ran.</summary>
  public static DevDoctorFixOutcome Done(string detail) => new(true, detail);

  /// <summary>The fix did not work.</summary>
  public static DevDoctorFixOutcome Failed(string detail) => new(false, detail);
}
