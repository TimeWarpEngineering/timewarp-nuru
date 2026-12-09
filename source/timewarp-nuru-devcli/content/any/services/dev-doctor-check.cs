#region Purpose
// The extension point for `dev doctor`: one check of the machine or the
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

internal enum DevDoctorStatus
{
  Pass,

  Warn,

  Fail
}

internal enum DevDoctorFix
{
  None,

  Local,

  NeedsHuman
}

internal interface IDevDoctorCheck
{
  string Name { get; }

  string Area { get; }

  ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken);

  ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken) =>
    ValueTask.FromResult(DevDoctorFixOutcome.NoFixDevDoctorFixOutcome);
}

internal readonly record struct DevDoctorCheckResult
(
  DevDoctorStatus DevDoctorStatus,
  string Detail,
  string? Remedy = null,
  DevDoctorFix DevDoctorFix = DevDoctorFix.None
)
{
  public static DevDoctorCheckResult Pass(string detail) => new(DevDoctorStatus.Pass, detail);

  public static DevDoctorCheckResult Warn(string detail, string remedy, DevDoctorFix devDoctorFix = DevDoctorFix.None) =>
    new(DevDoctorStatus.Warn, detail, remedy, devDoctorFix);

  public static DevDoctorCheckResult Fail(string detail, string remedy, DevDoctorFix devDoctorFix = DevDoctorFix.None) =>
    new(DevDoctorStatus.Fail, detail, remedy, devDoctorFix);
}

internal readonly record struct DevDoctorFixOutcome(bool Succeeded, string Detail)
{
  public static DevDoctorFixOutcome NoFixDevDoctorFixOutcome => new(false, "this check has no automatic fix");

  public static DevDoctorFixOutcome Done(string detail) => new(true, detail);

  public static DevDoctorFixOutcome Failed(string detail) => new(false, detail);
}
