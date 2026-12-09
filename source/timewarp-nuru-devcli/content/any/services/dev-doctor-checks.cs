#region Purpose
// The registry `dev doctor` reads its checks from: DevCli's common checks,
// then the checks the repo adds.
#endregion
#region Design
// Same shape as DevAuditChecks: a partial method, not DI or reflection. DevCli is source-only,
// so this class compiles into the consuming dev CLI's own assembly. A repo with its own checks
// adds, in its tools/dev-cli:
//
//   internal static partial class DevDoctorChecks
//   {
//     static partial void AddRepoChecks(List<IDevDoctorCheck> checks) => checks.Add(new MyCheck());
//   }
//
// A repo without checks writes nothing, the call compiles away, and the common checks still
// run. Common() is public so a test or a caller can run the shipped checks on their own.
#endregion

namespace DevCli;

internal static partial class DevDoctorChecks
{
  public const string DotNetArea = "dotnet";

  public const string DevCliArea = "dev-cli";

  public const string NuGetArea = "nuget";

  public const string ToolsArea = "tools";

  public static IReadOnlyList<IDevDoctorCheck> All()
  {
    List<IDevDoctorCheck> checks = [.. Common()];
    AddRepoChecks(checks);
    return checks;
  }

  public static IReadOnlyList<IDevDoctorCheck> Common() =>
  [
    new DotNetSdkDoctorCheck(),
    new AotToolchainDoctorCheck(),
    new DevBinaryDoctorCheck(),
    new GitHubPackagesSourceDoctorCheck(),
    new GitHubPackagesCredentialDoctorCheck(),
    new GhDoctorCheck(),
    new PwshDoctorCheck(),
    new GitDoctorCheck()
  ];

  static partial void AddRepoChecks(List<IDevDoctorCheck> checks);
}
