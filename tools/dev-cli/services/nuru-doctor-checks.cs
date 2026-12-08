#region Purpose
// Registers Nuru's own `dev doctor` checks after DevCli's common ones (kanban task 611).
#endregion
#region Design
// The one implementation of DevDoctorChecks.AddRepoChecks for this dev CLI. The check lives in
// its own file (runfile-cache-doctor-check.cs) so tests can compile it without this partial
// method body, which a test file implements itself.
#endregion

namespace DevCli;

internal static partial class DevDoctorChecks
{
  static partial void AddRepoChecks(List<IDevDoctorCheck> checks) => checks.Add(new RunfileCacheDoctorCheck());
}
