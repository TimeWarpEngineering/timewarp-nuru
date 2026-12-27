#region Purpose
// The `dev doctor` checks of area dotnet: the .NET SDK satisfies the repo's
// global.json, and the native AOT toolchain `dev self-install` needs is present.
#endregion
#region Design
// SDK: `dotnet --version` run in the repo root. The dotnet host resolves global.json itself,
// version, rollForward and allowPrerelease included, and exits non-zero when no installed SDK
// satisfies it, so this check does not re-implement the roll-forward rules. global.json is read
// only to name what it asks for. Installing an SDK needs a human.
//
// AOT toolchain, per OS, by file and PATH lookups (plus one local `xcode-select -p` or
// vswhere call): Linux needs clang on PATH and zlib.h in a system include folder; macOS needs
// the Xcode command line tools; Windows needs the Visual Studio C++ tools. The remedy is the
// install command for the package manager found on PATH. It needs sudo, so it is NeedsHuman.

// A global.json without sdk.version leaves SDK selection to the host. Malformed JSON fails with a fix-the-file remedy. A
// missing dotnet on PATH fails as NeedsHuman, since installing an SDK needs a person.
#endregion

namespace DevCli;

internal sealed class DotNetSdkDoctorCheck : IDevDoctorCheck
{
  public string Name => "dotnet-sdk";

  public string Area => DevDoctorChecks.DotNetArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    string globalJsonPath = Path.Combine(devDoctorContext.RepoRoot, "global.json");
    string? requested = null;
    if (File.Exists(globalJsonPath))
    {
      string globalJson = await File.ReadAllTextAsync(globalJsonPath, cancellationToken).ConfigureAwait(false);
      if (!TryReadRequest(globalJson, out requested))
      {
        return DevDoctorCheckResult.Fail("global.json does not parse", "fix global.json; see https://learn.microsoft.com/dotnet/core/tools/global-json");
      }
    }

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync("dotnet", ["--version"], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    if (commandOutput is null)
    {
      return DevDoctorCheckResult.Fail("dotnet is not on PATH", "install the .NET SDK: https://dotnet.microsoft.com/download", DevDoctorFix.NeedsHuman);
    }

    if (commandOutput.ExitCode != 0)
    {
      return SdkResolutionFailure(requested, DevDoctorPath.FirstLine(commandOutput));
    }

    string version = commandOutput.Stdout.Trim();
    return requested is null
      ? DevDoctorCheckResult.Pass($"SDK {version} (no SDK version requested)")
      : DevDoctorCheckResult.Pass($"SDK {version} satisfies global.json {requested}");
  }

  public static DevDoctorCheckResult SdkResolutionFailure(string? requested, string firstLine) =>
    requested is null
      ? DevDoctorCheckResult.Fail
      (
        $"dotnet found no usable SDK: {firstLine}",
        "install the .NET SDK: https://dotnet.microsoft.com/download",
        DevDoctorFix.NeedsHuman
      )
      : DevDoctorCheckResult.Fail
      (
        $"no installed SDK satisfies global.json {requested}: {firstLine}",
        $"install a .NET SDK global.json accepts ({requested}): https://dotnet.microsoft.com/download",
        DevDoctorFix.NeedsHuman
      );

  public static bool TryReadRequest(string globalJson, out string? request)
  {
    request = null;
    try
    {
      System.Text.Json.JsonDocumentOptions jsonDocumentOptions = new()
      {
        CommentHandling = System.Text.Json.JsonCommentHandling.Skip,
        AllowTrailingCommas = true
      };
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(globalJson, jsonDocumentOptions);
      if (jsonDocument.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object ||
          !jsonDocument.RootElement.TryGetProperty("sdk", out System.Text.Json.JsonElement sdk) ||
          sdk.ValueKind != System.Text.Json.JsonValueKind.Object ||
          !sdk.TryGetProperty("version", out System.Text.Json.JsonElement version) ||
          version.ValueKind != System.Text.Json.JsonValueKind.String)
      {
        return true;
      }

      string rollForward = sdk.TryGetProperty("rollForward", out System.Text.Json.JsonElement rollForwardElement) &&
        rollForwardElement.ValueKind == System.Text.Json.JsonValueKind.String
          ? rollForwardElement.GetString() ?? "latestPatch"
          : "latestPatch";
      request = $"{version.GetString()} (rollForward {rollForward})";
      return true;
    }
    catch (System.Text.Json.JsonException)
    {
      return false;
    }
  }
}

internal sealed class AotToolchainDoctorCheck : IDevDoctorCheck
{
  private static readonly string[] ZlibHeaderPaths = ["/usr/include/zlib.h", "/usr/local/include/zlib.h"];

  public string Name => "aot-toolchain";

  public string Area => DevDoctorChecks.DotNetArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    if (OperatingSystem.IsWindows())
    {
      return await WindowsAsync(devDoctorContext, cancellationToken).ConfigureAwait(false);
    }

    if (OperatingSystem.IsMacOS())
    {
      CommandOutput? commandOutput = await DevDoctorPath
        .RunAsync("xcode-select", ["-p"], devDoctorContext.RepoRoot, cancellationToken)
        .ConfigureAwait(false);
      return commandOutput is { ExitCode: 0 }
        ? DevDoctorCheckResult.Pass($"Xcode command line tools at {commandOutput.Stdout.Trim()}")
        : DevDoctorCheckResult.Fail("Xcode command line tools are missing; dev self-install needs them", "xcode-select --install", DevDoctorFix.NeedsHuman);
    }

    string? clang = DevDoctorPath.Find("clang");
    string? zlibHeader = ZlibHeaderPaths.FirstOrDefault(File.Exists);
    if (clang is not null && zlibHeader is not null)
    {
      return DevDoctorCheckResult.Pass($"clang at {clang}, zlib headers at {zlibHeader}");
    }

    List<string> missing = [];
    if (clang is null)
    {
      missing.Add("clang");
    }

    if (zlibHeader is null)
    {
      missing.Add("zlib headers (zlib.h)");
    }

    return DevDoctorCheckResult.Fail
    (
      $"{string.Join(" and ", missing)} missing; dev self-install (native AOT) needs them",
      LinuxInstallCommand(),
      DevDoctorFix.NeedsHuman
    );
  }

  public static string LinuxInstallCommand()
  {
    (string Manager, string Command)[] installs =
    [
      ("apt-get", "sudo apt-get install clang zlib1g-dev"),
      ("dnf", "sudo dnf install clang zlib-devel"),
      ("pacman", "sudo pacman -S clang zlib"),
      ("zypper", "sudo zypper install clang zlib-devel"),
      ("apk", "sudo apk add clang zlib-dev")
    ];
    foreach ((string manager, string command) in installs)
    {
      if (DevDoctorPath.Find(manager) is not null)
      {
        return command;
      }
    }

    return "install clang and the zlib development headers with your package manager";
  }

  private static async Task<DevDoctorCheckResult> WindowsAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    const string Remedy = "install Visual Studio (or Build Tools) with the \"Desktop development with C++\" workload";
    string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
    string vswhere = Path.Combine(programFiles, "Microsoft Visual Studio", "Installer", "vswhere.exe");
    if (!File.Exists(vswhere))
    {
      return DevDoctorCheckResult.Fail("Visual Studio installer (vswhere.exe) not found; native AOT needs the C++ tools", Remedy, DevDoctorFix.NeedsHuman);
    }

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync
      (
        vswhere,
        ["-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "installationPath"],
        devDoctorContext.RepoRoot,
        cancellationToken
      )
      .ConfigureAwait(false);
    string installationPath = commandOutput?.Stdout.Trim() ?? string.Empty;
    return commandOutput is { ExitCode: 0 } && installationPath.Length > 0
      ? DevDoctorCheckResult.Pass($"Visual Studio C++ tools at {installationPath}")
      : DevDoctorCheckResult.Fail("Visual Studio C++ tools not installed; native AOT needs them", Remedy, DevDoctorFix.NeedsHuman);
  }
}
