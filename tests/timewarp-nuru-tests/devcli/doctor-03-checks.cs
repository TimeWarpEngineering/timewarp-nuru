#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the file-reading `dev doctor` checks against temp folders (kanban task 611): ./bin/dev
// missing (fail, Local fix) or stale (warn) or current, the GitHub Packages source lookup (the
// effective source list, so a checkout nuget.config that clears is honored), the
// global.json reader, and Nuru's runfile-cache check.
#endregion

#region Design
// - Checks that start processes (SDK, AOT toolchain, gh, git) are not tested here; `dev doctor` itself exercises them.
// - Temp folder cleanup is best effort: a leftover temp folder is harmless.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class DevDoctorCheckTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevDoctorCheckTests>();

  public static async Task Dev_binary_missing_fails_with_a_local_fix()
  {
    using TempCheckout tempCheckout = TempCheckout.WithDevCli();

    DevDoctorCheckResult devDoctorCheckResult = await new DevBinaryDoctorCheck().RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Fail);
    devDoctorCheckResult.Detail.ShouldContain("missing");
    devDoctorCheckResult.Remedy.ShouldBe("dotnet run tools/dev-cli/dev.cs -- self-install");
    devDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
  }

  public static async Task Dev_binary_older_than_a_dev_cli_file_warns()
  {
    using TempCheckout tempCheckout = TempCheckout.WithDevCli();
    File.SetLastWriteTimeUtc(Path.Combine(tempCheckout.Root, "tools", "dev-cli", "dev.cs"), DateTime.UtcNow.AddHours(-3));
    string binary = tempCheckout.Write(Path.Combine("bin", OperatingSystem.IsWindows() ? "dev.exe" : "dev"), "binary");
    File.SetLastWriteTimeUtc(binary, DateTime.UtcNow.AddHours(-2));
    string newer = tempCheckout.Write(Path.Combine("tools", "dev-cli", "endpoints", "new-command.cs"), "// new");
    File.SetLastWriteTimeUtc(newer, DateTime.UtcNow.AddHours(-1));

    DevDoctorCheckResult devDoctorCheckResult = await new DevBinaryDoctorCheck().RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    devDoctorCheckResult.Detail.ShouldContain("tools/dev-cli/endpoints/new-command.cs");
    devDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
  }

  public static async Task Dev_binary_older_than_a_root_build_input_warns()
  {
    foreach (string input in new[] { "Directory.Packages.props", "Directory.Build.props", "global.json" })
    {
      using TempCheckout tempCheckout = TempCheckout.WithDevCli();
      string binary = tempCheckout.Write(DevBinaryDoctorCheck.BinaryPath(tempCheckout.Root), "binary");
      File.SetLastWriteTimeUtc(binary, DateTime.UtcNow.AddHours(1));
      File.SetLastWriteTimeUtc(tempCheckout.Write(input, "{}"), DateTime.UtcNow.AddHours(2));

      DevDoctorCheckResult devDoctorCheckResult = await new DevBinaryDoctorCheck().RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

      devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
      devDoctorCheckResult.Detail.ShouldContain(input);
      devDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
    }
  }

  public static async Task Successful_install_clears_a_stale_global_json_warning()
  {
    using TempCheckout tempCheckout = TempCheckout.WithDevCli();
    DateTime now = DateTime.UtcNow;
    File.SetLastWriteTimeUtc(Path.Combine(tempCheckout.Root, "tools", "dev-cli", "dev.cs"), now.AddHours(-3));
    string binary = tempCheckout.Write(DevBinaryDoctorCheck.BinaryPath(tempCheckout.Root), "binary");
    File.SetLastWriteTimeUtc(binary, now.AddHours(-2));
    File.SetLastWriteTimeUtc(tempCheckout.Write("global.json", "{}"), now.AddHours(-1));

    DevBinaryDoctorCheck devBinaryDoctorCheck = new();
    DevDoctorCheckResult beforeDevDoctorCheckResult = await devBinaryDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    beforeDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    beforeDevDoctorCheckResult.Detail.ShouldContain("global.json");

    DevBinaryDoctorCheck.MarkInstalled(tempCheckout.Root);

    DevDoctorCheckResult afterDevDoctorCheckResult = await devBinaryDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    afterDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
  }

  public static async Task Dev_binary_newer_than_every_dev_cli_file_passes()
  {
    using TempCheckout tempCheckout = TempCheckout.WithDevCli();
    File.SetLastWriteTimeUtc(Path.Combine(tempCheckout.Root, "tools", "dev-cli", "dev.cs"), DateTime.UtcNow.AddHours(-2));
    string buildOutput = tempCheckout.Write(Path.Combine("tools", "dev-cli", "obj", "later.cs"), "// build output");
    File.SetLastWriteTimeUtc(buildOutput, DateTime.UtcNow.AddHours(1));
    tempCheckout.Write(Path.Combine("bin", OperatingSystem.IsWindows() ? "dev.exe" : "dev"), "binary");

    DevDoctorCheckResult devDoctorCheckResult = await new DevBinaryDoctorCheck().RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
  }

  public static async Task Dev_binary_passes_without_a_dev_cli()
  {
    using TempCheckout tempCheckout = new();

    DevDoctorCheckResult devDoctorCheckResult = await new DevBinaryDoctorCheck().RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
  }

  public static async Task Default_feeds_skip_both_checks_even_with_a_user_source()
  {
    using TempCheckout tempCheckout = new();
    tempCheckout.Write(DevCliConfigLocator.VendorConfigRelativePath, "{}");
    string userConfig = tempCheckout.Write("user/NuGet.Config", NuGetConfig("feed", DevDoctorNuGetConfig.SourceUrl));
    GitHubPackagesSourceDoctorCheck gitHubPackagesSourceDoctorCheck = new(userConfig, _ => throw new InvalidOperationException("Unexpected token lookup"));
    GitHubPackagesCredentialDoctorCheck gitHubPackagesCredentialDoctorCheck = new(userConfig);

    foreach (bool clear in new[] { false, true })
    {
      tempCheckout.Write("nuget.config", NuGetConfig("nuget.org", "https://api.nuget.org/v3/index.json", clear: clear));
      DevDoctorCheckResult sourceDevDoctorCheckResult = await gitHubPackagesSourceDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
      DevDoctorCheckResult credentialDevDoctorCheckResult = await gitHubPackagesCredentialDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

      sourceDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
      sourceDevDoctorCheckResult.Detail.ShouldContain("not applicable");
      sourceDevDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.None);
      credentialDevDoctorCheckResult.ShouldBe(sourceDevDoctorCheckResult);
    }
  }

  public static async Task Github_packages_source_missing_warns_with_a_user_config_fix()
  {
    using TempCheckout tempCheckout = TempCheckout.WithGitHubPackages();
    tempCheckout.Write("nuget.config", NuGetConfig("nuget.org", "https://api.nuget.org/v3/index.json"));
    string userConfig = Path.Combine(tempCheckout.Root, "user", "NuGet.Config");
    GitHubPackagesSourceDoctorCheck gitHubPackagesSourceDoctorCheck = new(userConfig, _ => Task.FromResult<GitHubPackagesCredential?>(new GitHubPackagesCredential("secret-token", "GH_TOKEN")));

    DevDoctorCheckResult devDoctorCheckResult = await gitHubPackagesSourceDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    devDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
    devDoctorCheckResult.Remedy.ShouldNotBeNull();
    devDoctorCheckResult.Remedy.ShouldContain("--configfile");
    devDoctorCheckResult.Remedy.ShouldContain(userConfig);
    devDoctorCheckResult.Remedy.ShouldContain("token from GH_TOKEN");
    devDoctorCheckResult.Remedy.ShouldNotContain("secret-token");
  }

  public static async Task Github_packages_source_missing_with_no_token_needs_a_human()
  {
    using TempCheckout tempCheckout = TempCheckout.WithGitHubPackages();
    string userConfig = Path.Combine(tempCheckout.Root, "user", "NuGet.Config");
    GitHubPackagesSourceDoctorCheck gitHubPackagesSourceDoctorCheck = new(userConfig, _ => Task.FromResult<GitHubPackagesCredential?>(null));

    DevDoctorCheckResult devDoctorCheckResult = await gitHubPackagesSourceDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    devDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.NeedsHuman);
    devDoctorCheckResult.Remedy.ShouldNotBeNull();
    devDoctorCheckResult.Remedy.ShouldContain("gh auth login");
  }

  public static async Task Github_packages_source_in_the_user_config_passes()
  {
    using TempCheckout tempCheckout = TempCheckout.WithGitHubPackages();
    string userConfig = tempCheckout.Write(Path.Combine("user", "NuGet.Config"), NuGetConfig("Time Warp", DevDoctorNuGetConfig.SourceUrl + "/", withCredential: true));

    DevDoctorCheckResult devDoctorCheckResult = await new GitHubPackagesSourceDoctorCheck(userConfig).RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    DevDoctorNuGetSource? foundDevDoctorNuGetSource = DevDoctorNuGetConfig.Find([userConfig]);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
    foundDevDoctorNuGetSource.ShouldNotBeNull();
    devDoctorCheckResult.Detail.ShouldContain("source Time Warp");
    foundDevDoctorNuGetSource.Value.Key.ShouldBe("Time Warp");
    foundDevDoctorNuGetSource.Value.HasStoredCredential.ShouldBeTrue();
  }

  public static async Task Github_packages_source_in_the_user_config_cleared_by_the_checkout_needs_a_human()
  {
    using TempCheckout tempCheckout = TempCheckout.WithGitHubPackages();
    tempCheckout.Write("nuget.config", NuGetConfig("nuget.org", "https://api.nuget.org/v3/index.json", clear: true));
    string userConfig = tempCheckout.Write(Path.Combine("user", "NuGet.Config"), NuGetConfig(DevDoctorNuGetConfig.SourceKey, DevDoctorNuGetConfig.SourceUrl, withCredential: true));
    string before = File.ReadAllText(userConfig);
    GitHubPackagesSourceDoctorCheck gitHubPackagesSourceDoctorCheck = new(userConfig, _ => Task.FromResult<GitHubPackagesCredential?>(new GitHubPackagesCredential("secret-token", "GH_TOKEN")));

    DevDoctorCheckResult devDoctorCheckResult = await gitHubPackagesSourceDoctorCheck.RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    DevDoctorFixOutcome devDoctorFixOutcome = await gitHubPackagesSourceDoctorCheck.FixAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    DevDoctorNuGetResolution devDoctorNuGetResolution = DevDoctorNuGetConfig.Resolve(DevDoctorNuGetConfig.ConfigPaths(userConfig, tempCheckout.Root));

    devDoctorCheckResult.DevDoctorStatus.ShouldNotBe(DevDoctorStatus.Pass);
    devDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.NeedsHuman);
    devDoctorCheckResult.Detail.ShouldContain("clears package sources");
    devDoctorCheckResult.Remedy.ShouldNotBeNull();
    devDoctorCheckResult.Remedy.ShouldContain("nuget.config");
    devDoctorFixOutcome.Succeeded.ShouldBeFalse();
    File.ReadAllText(userConfig).ShouldBe(before);
    devDoctorNuGetResolution.DevDoctorNuGetSource.ShouldBeNull();
    devDoctorNuGetResolution.ClearedBy.ShouldBe(Path.Combine(tempCheckout.Root, "nuget.config"));
  }

  public static async Task Github_packages_source_added_after_the_checkout_clear_passes()
  {
    using TempCheckout tempCheckout = new();
    tempCheckout.Write
    (
      "nuget.config",
      $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<configuration>\n  <packageSources>\n    <clear />\n    <add key=\"feed\" value=\"{DevDoctorNuGetConfig.SourceUrl}\" />\n  </packageSources>\n</configuration>\n"
    );
    string userConfig = tempCheckout.Write(Path.Combine("user", "NuGet.Config"), NuGetConfig("feed", "https://example.invalid/index.json", withCredential: true));

    DevDoctorCheckResult sourceDevDoctorCheckResult = await new GitHubPackagesSourceDoctorCheck(userConfig).RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    DevDoctorCheckResult credentialDevDoctorCheckResult = await new GitHubPackagesCredentialDoctorCheck(userConfig).RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    sourceDevDoctorCheckResult.Detail.ShouldContain("source feed");
    credentialDevDoctorCheckResult.Detail.ShouldContain("stored for source feed");

    DevDoctorNuGetSource? foundDevDoctorNuGetSource = DevDoctorNuGetConfig.Find(DevDoctorNuGetConfig.ConfigPaths(userConfig, tempCheckout.Root));

    foundDevDoctorNuGetSource.ShouldNotBeNull();
    foundDevDoctorNuGetSource.Value.ConfigPath.ShouldBe(Path.Combine(tempCheckout.Root, "nuget.config"));
    foundDevDoctorNuGetSource.Value.HasStoredCredential.ShouldBeTrue();
  }

  public static async Task Global_json_request_names_version_and_roll_forward()
  {
    DotNetSdkDoctorCheck.TryReadRequest("{ \"sdk\": { \"version\": \"11.0.100\", \"rollForward\": \"latestFeature\", } // comment\n}", out string? request).ShouldBeTrue();
    request.ShouldBe("11.0.100 (rollForward latestFeature)");
    DotNetSdkDoctorCheck.TryReadRequest("{ \"sdk\": { \"version\": \"11.0.100\" } }", out request).ShouldBeTrue();
    request.ShouldBe("11.0.100 (rollForward latestPatch)");

    await Task.CompletedTask;
  }

  public static async Task Global_json_without_a_version_is_distinct_from_malformed_json()
  {
    DotNetSdkDoctorCheck.TryReadRequest("{ \"msbuild-sdks\": {} }", out string? request).ShouldBeTrue();
    request.ShouldBeNull();
    DotNetSdkDoctorCheck.TryReadRequest("{ \"sdk\": {} }", out request).ShouldBeTrue();
    request.ShouldBeNull();
    DotNetSdkDoctorCheck.TryReadRequest("not json", out request).ShouldBeFalse();

    await Task.CompletedTask;
  }

  public static async Task Sdk_failure_names_global_json_only_when_a_version_was_requested()
  {
    DevDoctorCheckResult unpinnedDevDoctorCheckResult = DotNetSdkDoctorCheck.SdkResolutionFailure(null, "No SDKs found");
    unpinnedDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Fail);
    unpinnedDevDoctorCheckResult.Detail.ShouldBe("dotnet found no usable SDK: No SDKs found");
    unpinnedDevDoctorCheckResult.Remedy.ShouldBe("install the .NET SDK: https://dotnet.microsoft.com/download");
    unpinnedDevDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.NeedsHuman);

    DevDoctorCheckResult pinnedDevDoctorCheckResult = DotNetSdkDoctorCheck.SdkResolutionFailure("11.0.100", "No SDKs found");
    pinnedDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Fail);
    pinnedDevDoctorCheckResult.Detail.ShouldBe("no installed SDK satisfies global.json 11.0.100: No SDKs found");
    pinnedDevDoctorCheckResult.Remedy.ShouldBe("install a .NET SDK global.json accepts (11.0.100): https://dotnet.microsoft.com/download");
    pinnedDevDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.NeedsHuman);

    await Task.CompletedTask;
  }

  public static async Task Path_lookup_misses_an_unknown_command()
  {
    DevDoctorPath.Find("no-such-command-611-doctor").ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Runfile_cache_built_before_an_analyzer_change_warns()
  {
    using TempCheckout tempCheckout = new();
    string source = tempCheckout.Write(Path.Combine("source", "timewarp-nuru-analyzers", "generator.cs"), "// changed");
    File.SetLastWriteTimeUtc(source, DateTime.UtcNow.AddHours(-1));
    string cache = Path.Combine(tempCheckout.Root, "cache");
    File.SetLastWriteTimeUtc(tempCheckout.Write(Path.Combine("cache", "old-entry", "build-success.cache"), "ok"), DateTime.UtcNow.AddHours(-2));
    tempCheckout.Write(Path.Combine("cache", "new-entry", "build-success.cache"), "ok");
    tempCheckout.Write(Path.Combine("cache", "never-built", "build-start.cache"), "ok");

    DevDoctorCheckResult withGandaDevDoctorCheckResult = await new RunfileCacheDoctorCheck([cache], () => "/usr/bin/ganda").RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);
    DevDoctorCheckResult withoutGandaDevDoctorCheckResult = await new RunfileCacheDoctorCheck([cache], () => null).RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    withGandaDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    withGandaDevDoctorCheckResult.Detail.ShouldContain("1 of 2");
    withGandaDevDoctorCheckResult.Remedy.ShouldBe(RunfileCacheDoctorCheck.ClearCommand);
    withGandaDevDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
    withoutGandaDevDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    withoutGandaDevDoctorCheckResult.Remedy.ShouldBe(RunfileCacheDoctorCheck.ClearCommand);
    withoutGandaDevDoctorCheckResult.DevDoctorFix.ShouldBe(DevDoctorFix.None);
  }

  public static async Task Runfile_cache_built_after_the_analyzer_change_passes()
  {
    using TempCheckout tempCheckout = new();
    string source = tempCheckout.Write(Path.Combine("source", "timewarp-nuru-analyzers", "generator.cs"), "// changed");
    File.SetLastWriteTimeUtc(source, DateTime.UtcNow.AddHours(-1));
    tempCheckout.Write(Path.Combine("cache", "entry", "build-success.cache"), "ok");

    DevDoctorCheckResult devDoctorCheckResult = await new RunfileCacheDoctorCheck([Path.Combine(tempCheckout.Root, "cache"), Path.Combine(tempCheckout.Root, "absent")], () => null)
      .RunAsync(tempCheckout.DevDoctorContext, CancellationToken.None);

    devDoctorCheckResult.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
  }

  private static string NuGetConfig(string key, string url, bool withCredential = false, bool clear = false)
  {
    string clearElement = clear ? "    <clear />\n" : string.Empty;
    string credential = withCredential
      ? $"  <packageSourceCredentials>\n    <{System.Xml.XmlConvert.EncodeLocalName(key)}>\n      <add key=\"Username\" value=\"me\" />\n      <add key=\"ClearTextPassword\" value=\"token\" />\n    </{System.Xml.XmlConvert.EncodeLocalName(key)}>\n  </packageSourceCredentials>\n"
      : string.Empty;
    return $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<configuration>\n  <packageSources>\n{clearElement}    <add key=\"{key}\" value=\"{url}\" />\n  </packageSources>\n{credential}</configuration>\n";
  }
}

internal sealed class TempCheckout : IDisposable
{
  public TempCheckout()
  {
    Root = Path.Combine(Path.GetTempPath(), "dev-doctor-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(Root);
    DevDoctorContext = new DevDoctorContext(Root);
  }

  public string Root { get; }

  public DevDoctorContext DevDoctorContext { get; }

  public static TempCheckout WithGitHubPackages()
  {
    TempCheckout tempCheckout = new();
    tempCheckout.Write(DevCliConfigLocator.VendorConfigRelativePath, """{ "checkVersionConfig": { "feeds": "nuget.org,github-packages" } }""");
    return tempCheckout;
  }

  public static TempCheckout WithDevCli()
  {
    TempCheckout tempCheckout = new();
    tempCheckout.Write(Path.Combine("tools", "dev-cli", "dev.cs"), "// dev");
    return tempCheckout;
  }

  public string Write(string relativePath, string content)
  {
    string path = Path.Combine(Root, relativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content);
    return path;
  }

  public void Dispose()
  {
    try
    {
      Directory.Delete(Root, recursive: true);
    }
    catch (IOException)
    {
    }
  }
}

}
