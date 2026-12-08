#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the file-reading `dev doctor` checks against temp folders (kanban task 611): ./bin/dev
// missing (fail, Local fix) or stale (warn) or current, the GitHub Packages source lookup (the
// effective source list, so a checkout nuget.config that clears is honored), the
// global.json reader, and Nuru's runfile-cache check.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

/// <summary>
/// The doctor checks that read only files, each pointed at a temp checkout. Checks that start
/// processes (SDK, AOT toolchain, gh, git) are exercised by running `dev doctor` itself.
/// </summary>
[TestTag("DevCli")]
public class DevDoctorCheckTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevDoctorCheckTests>();

  public static async Task Dev_binary_missing_fails_with_a_local_fix()
  {
    using TempCheckout checkout = TempCheckout.WithDevCli();

    DevDoctorCheckResult result = await new DevBinaryDoctorCheck().RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Fail);
    result.Detail.ShouldContain("missing");
    result.Remedy.ShouldBe("dotnet run tools/dev-cli/dev.cs -- self-install");
    result.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
  }

  public static async Task Dev_binary_older_than_a_dev_cli_file_warns()
  {
    using TempCheckout checkout = TempCheckout.WithDevCli();
    File.SetLastWriteTimeUtc(Path.Combine(checkout.Root, "tools", "dev-cli", "dev.cs"), DateTime.UtcNow.AddHours(-3));
    string binary = checkout.Write(Path.Combine("bin", OperatingSystem.IsWindows() ? "dev.exe" : "dev"), "binary");
    File.SetLastWriteTimeUtc(binary, DateTime.UtcNow.AddHours(-2));
    string newer = checkout.Write(Path.Combine("tools", "dev-cli", "endpoints", "new-command.cs"), "// new");
    File.SetLastWriteTimeUtc(newer, DateTime.UtcNow.AddHours(-1));

    DevDoctorCheckResult result = await new DevBinaryDoctorCheck().RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    result.Detail.ShouldContain("tools/dev-cli/endpoints/new-command.cs");
    result.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
  }

  public static async Task Dev_binary_newer_than_every_dev_cli_file_passes()
  {
    using TempCheckout checkout = TempCheckout.WithDevCli();
    File.SetLastWriteTimeUtc(Path.Combine(checkout.Root, "tools", "dev-cli", "dev.cs"), DateTime.UtcNow.AddHours(-2));
    string buildOutput = checkout.Write(Path.Combine("tools", "dev-cli", "obj", "later.cs"), "// build output");
    File.SetLastWriteTimeUtc(buildOutput, DateTime.UtcNow.AddHours(1));
    checkout.Write(Path.Combine("bin", OperatingSystem.IsWindows() ? "dev.exe" : "dev"), "binary");

    DevDoctorCheckResult result = await new DevBinaryDoctorCheck().RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
  }

  public static async Task Dev_binary_passes_without_a_dev_cli()
  {
    using TempCheckout checkout = new();

    DevDoctorCheckResult result = await new DevBinaryDoctorCheck().RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
  }

  public static async Task Github_packages_source_missing_warns_with_a_user_config_fix()
  {
    using TempCheckout checkout = new();
    checkout.Write("nuget.config", NuGetConfig("nuget.org", "https://api.nuget.org/v3/index.json"));
    string userConfig = Path.Combine(checkout.Root, "user", "NuGet.Config");
    GitHubPackagesSourceDoctorCheck check = new(userConfig, _ => Task.FromResult<GitHubPackagesCredential?>(new GitHubPackagesCredential("secret-token", "GH_TOKEN")));

    DevDoctorCheckResult result = await check.RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    result.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
    result.Remedy.ShouldNotBeNull();
    result.Remedy.ShouldContain("--configfile");
    result.Remedy.ShouldContain(userConfig);
    result.Remedy.ShouldContain("token from GH_TOKEN");
    result.Remedy.ShouldNotContain("secret-token");
  }

  public static async Task Github_packages_source_missing_with_no_token_needs_a_human()
  {
    using TempCheckout checkout = new();
    string userConfig = Path.Combine(checkout.Root, "user", "NuGet.Config");
    GitHubPackagesSourceDoctorCheck check = new(userConfig, _ => Task.FromResult<GitHubPackagesCredential?>(null));

    DevDoctorCheckResult result = await check.RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    result.DevDoctorFix.ShouldBe(DevDoctorFix.NeedsHuman);
    result.Remedy.ShouldNotBeNull();
    result.Remedy.ShouldContain("gh auth login");
  }

  public static async Task Github_packages_source_in_the_user_config_passes()
  {
    using TempCheckout checkout = new();
    string userConfig = checkout.Write(Path.Combine("user", "NuGet.Config"), NuGetConfig("Time Warp", DevDoctorNuGetConfig.SourceUrl + "/", withCredential: true));

    DevDoctorCheckResult result = await new GitHubPackagesSourceDoctorCheck(userConfig).RunAsync(checkout.Context, CancellationToken.None);
    DevDoctorNuGetSource? found = DevDoctorNuGetConfig.Find([userConfig]);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
    found.ShouldNotBeNull();
    found.Value.Key.ShouldBe("Time Warp");
    found.Value.HasStoredCredential.ShouldBeTrue();
  }

  public static async Task Github_packages_source_in_the_user_config_cleared_by_the_checkout_needs_a_human()
  {
    using TempCheckout checkout = new();
    checkout.Write("nuget.config", NuGetConfig("nuget.org", "https://api.nuget.org/v3/index.json", clear: true));
    string userConfig = checkout.Write(Path.Combine("user", "NuGet.Config"), NuGetConfig(DevDoctorNuGetConfig.SourceKey, DevDoctorNuGetConfig.SourceUrl, withCredential: true));
    string before = File.ReadAllText(userConfig);
    GitHubPackagesSourceDoctorCheck check = new(userConfig, _ => Task.FromResult<GitHubPackagesCredential?>(new GitHubPackagesCredential("secret-token", "GH_TOKEN")));

    DevDoctorCheckResult result = await check.RunAsync(checkout.Context, CancellationToken.None);
    DevDoctorFixOutcome fixOutcome = await check.FixAsync(checkout.Context, CancellationToken.None);
    DevDoctorNuGetResolution resolution = DevDoctorNuGetConfig.Resolve(DevDoctorNuGetConfig.ConfigPaths(userConfig, checkout.Root));

    result.DevDoctorStatus.ShouldNotBe(DevDoctorStatus.Pass);
    result.DevDoctorFix.ShouldBe(DevDoctorFix.NeedsHuman);
    result.Detail.ShouldContain("clears package sources");
    result.Remedy.ShouldNotBeNull();
    result.Remedy.ShouldContain("nuget.config");
    fixOutcome.Succeeded.ShouldBeFalse();
    File.ReadAllText(userConfig).ShouldBe(before);
    resolution.DevDoctorNuGetSource.ShouldBeNull();
    resolution.ClearedBy.ShouldBe(Path.Combine(checkout.Root, "nuget.config"));
  }

  public static async Task Github_packages_source_added_after_the_checkout_clear_passes()
  {
    using TempCheckout checkout = new();
    checkout.Write
    (
      "nuget.config",
      $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<configuration>\n  <packageSources>\n    <clear />\n    <add key=\"feed\" value=\"{DevDoctorNuGetConfig.SourceUrl}\" />\n  </packageSources>\n</configuration>\n"
    );
    string userConfig = checkout.Write(Path.Combine("user", "NuGet.Config"), NuGetConfig("feed", "https://example.invalid/index.json", withCredential: true));

    DevDoctorNuGetSource? found = DevDoctorNuGetConfig.Find(DevDoctorNuGetConfig.ConfigPaths(userConfig, checkout.Root));

    found.ShouldNotBeNull();
    found.Value.ConfigPath.ShouldBe(Path.Combine(checkout.Root, "nuget.config"));
    found.Value.HasStoredCredential.ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Global_json_request_names_version_and_roll_forward()
  {
    DotNetSdkDoctorCheck.ReadRequest("{ \"sdk\": { \"version\": \"11.0.100\", \"rollForward\": \"latestFeature\", } // comment\n}")
      .ShouldBe("11.0.100 (rollForward latestFeature)");
    DotNetSdkDoctorCheck.ReadRequest("{ \"sdk\": { \"version\": \"11.0.100\" } }").ShouldBe("11.0.100 (rollForward latestPatch)");
    DotNetSdkDoctorCheck.ReadRequest("{ \"msbuild-sdks\": {} }").ShouldBeNull();
    DotNetSdkDoctorCheck.ReadRequest("not json").ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Path_lookup_misses_an_unknown_command()
  {
    DevDoctorPath.Find("no-such-command-611-doctor").ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Runfile_cache_built_before_an_analyzer_change_warns()
  {
    using TempCheckout checkout = new();
    string source = checkout.Write(Path.Combine("source", "timewarp-nuru-analyzers", "generator.cs"), "// changed");
    File.SetLastWriteTimeUtc(source, DateTime.UtcNow.AddHours(-1));
    string cache = Path.Combine(checkout.Root, "cache");
    File.SetLastWriteTimeUtc(checkout.Write(Path.Combine("cache", "old-entry", "build-success.cache"), "ok"), DateTime.UtcNow.AddHours(-2));
    checkout.Write(Path.Combine("cache", "new-entry", "build-success.cache"), "ok");
    checkout.Write(Path.Combine("cache", "never-built", "build-start.cache"), "ok");

    DevDoctorCheckResult withGanda = await new RunfileCacheDoctorCheck([cache], () => "/usr/bin/ganda").RunAsync(checkout.Context, CancellationToken.None);
    DevDoctorCheckResult withoutGanda = await new RunfileCacheDoctorCheck([cache], () => null).RunAsync(checkout.Context, CancellationToken.None);

    withGanda.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    withGanda.Detail.ShouldContain("1 of 2");
    withGanda.Remedy.ShouldBe(RunfileCacheDoctorCheck.ClearCommand);
    withGanda.DevDoctorFix.ShouldBe(DevDoctorFix.Local);
    withoutGanda.DevDoctorStatus.ShouldBe(DevDoctorStatus.Warn);
    withoutGanda.Remedy.ShouldBe(RunfileCacheDoctorCheck.ClearCommand);
    withoutGanda.DevDoctorFix.ShouldBe(DevDoctorFix.None);
  }

  public static async Task Runfile_cache_built_after_the_analyzer_change_passes()
  {
    using TempCheckout checkout = new();
    string source = checkout.Write(Path.Combine("source", "timewarp-nuru-analyzers", "generator.cs"), "// changed");
    File.SetLastWriteTimeUtc(source, DateTime.UtcNow.AddHours(-1));
    checkout.Write(Path.Combine("cache", "entry", "build-success.cache"), "ok");

    DevDoctorCheckResult result = await new RunfileCacheDoctorCheck([Path.Combine(checkout.Root, "cache"), Path.Combine(checkout.Root, "absent")], () => null)
      .RunAsync(checkout.Context, CancellationToken.None);

    result.DevDoctorStatus.ShouldBe(DevDoctorStatus.Pass);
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

/// <summary>A temp folder standing in for a checkout; deleted on dispose.</summary>
internal sealed class TempCheckout : IDisposable
{
  public TempCheckout()
  {
    Root = Path.Combine(Path.GetTempPath(), "dev-doctor-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(Root);
    Context = new DevDoctorContext(Root);
  }

  public string Root { get; }

  public DevDoctorContext Context { get; }

  /// <summary>A checkout with tools/dev-cli/dev.cs.</summary>
  public static TempCheckout WithDevCli()
  {
    TempCheckout checkout = new();
    checkout.Write(Path.Combine("tools", "dev-cli", "dev.cs"), "// dev");
    return checkout;
  }

  /// <summary>Writes <paramref name="content"/> to <paramref name="relativePath"/> and returns the full path.</summary>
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
      // Best effort: a temp folder left behind is harmless.
    }
  }
}

} // namespace TimeWarp.Nuru.Tests.DevCli
