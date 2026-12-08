#region Purpose
// The registry `dev doctor` reads its checks from (kanban task 611): DevCli's common checks,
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

/// <summary>
/// The <see cref="IDevDoctorCheck"/> list: DevCli's common checks, then the repo's, in run order.
/// </summary>
internal static partial class DevDoctorChecks
{
  /// <summary>Area of the .NET SDK and native AOT toolchain checks.</summary>
  public const string DotNetArea = "dotnet";

  /// <summary>Area of the <c>./bin/dev</c> check.</summary>
  public const string DevCliArea = "dev-cli";

  /// <summary>Area of the GitHub Packages source and credential checks.</summary>
  public const string NuGetArea = "nuget";

  /// <summary>Area of the <c>gh</c>, <c>pwsh</c> and <c>git</c> checks.</summary>
  public const string ToolsArea = "tools";

  /// <summary>Returns the common checks followed by every check the repo added in <c>AddRepoChecks</c>.</summary>
  public static IReadOnlyList<IDevDoctorCheck> All()
  {
    List<IDevDoctorCheck> checks = [.. Common()];
    AddRepoChecks(checks);
    return checks;
  }

  /// <summary>The checks DevCli ships for every repo, in run order.</summary>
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

  /// <summary>Implemented by the repo's own tools/dev-cli to add its checks in run order.</summary>
  static partial void AddRepoChecks(List<IDevDoctorCheck> checks);
}
