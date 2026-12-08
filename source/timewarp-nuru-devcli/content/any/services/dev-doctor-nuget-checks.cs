#region Purpose
// The `dev doctor` checks of area nuget (kanban task 611): the TimeWarp GitHub Packages NuGet
// source is configured, and a credential for it exists.
#endregion
#region Design
// Both read files and local credential stores only; neither calls the feed, so the default run
// makes no network call. That also means a token's read:packages scope is not checked here.
//
// Source: looked up in the user NuGet config (%APPDATA%\NuGet\NuGet.Config on Windows,
// ~/.nuget/NuGet/NuGet.Config elsewhere) and in the checkout's own nuget.config. Missing warns:
// a repo whose nuget.config lists only nuget.org still builds, but TimeWarp prerelease packages
// and other org repos need the source. The fix is Local only when GitHubPackagesCredential finds
// a token: `dotnet nuget add source ... --username --password --configfile <user config>`.
// A source added with no credential would make every restore that reads the user config fail
// with 401, so with no token the remedy is the gh login (NeedsHuman) and --fix adds nothing.
// The token is stored in the user config (clear text off Windows, where NuGet cannot encrypt;
// the same token gh already keeps on disk). --configfile is always passed so the fix can never
// write the checkout's tracked nuget.config. `dotnet nuget remove source TimeWarpEngineering`
// reverses it, credential included. A user config that does not exist yet is created first
// with an empty packageSources. The username is gh's stored user (`gh config get user`, a local
// read) or "git"; GitHub Packages authenticates by the token.
//
// Credential: a packageSourceCredentials entry for the source's key in the same config passes;
// otherwise GitHubPackagesCredential (GITHUB_TOKEN, GH_TOKEN, `gh auth token`), the same lookup
// `dev check-version` and `dev release` use against that feed. None fails: those commands fail
// closed without it. The remedy is a gh login, which is interactive, so NeedsHuman.
#endregion

namespace DevCli;

/// <summary>Where a NuGet source was found.</summary>
/// <param name="ConfigPath">The NuGet config file that lists it.</param>
/// <param name="Key">The source's key in that file.</param>
/// <param name="HasStoredCredential">The same file has a username and password for that key.</param>
internal readonly record struct DevDoctorNuGetSource(string ConfigPath, string Key, bool HasStoredCredential);

/// <summary>Reads NuGet config files for the TimeWarp GitHub Packages source.</summary>
internal static class DevDoctorNuGetConfig
{
  /// <summary>The org GitHub Packages feed.</summary>
  public const string SourceUrl = "https://nuget.pkg.github.com/TimeWarpEngineering/index.json";

  /// <summary>The key <c>--fix</c> adds the source under.</summary>
  public const string SourceKey = "TimeWarpEngineering";

  /// <summary>The user-level NuGet config path for this OS.</summary>
  public static string UserConfigPath() =>
    OperatingSystem.IsWindows()
      ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NuGet", "NuGet.Config")
      : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "NuGet", "NuGet.Config");

  /// <summary>The config files to search: the user config, then the checkout's nuget.config in any casing.</summary>
  public static IReadOnlyList<string> ConfigPaths(string userConfigPath, string repoRoot)
  {
    List<string> paths = [userConfigPath];
    if (Directory.Exists(repoRoot))
    {
      paths.AddRange
      (
        Directory.EnumerateFiles(repoRoot)
          .Where(path => string.Equals(Path.GetFileName(path), "nuget.config", StringComparison.OrdinalIgnoreCase))
      );
    }

    return paths;
  }

  /// <summary>The first of <paramref name="configPaths"/> that lists <see cref="SourceUrl"/>, or null.</summary>
  public static DevDoctorNuGetSource? Find(IEnumerable<string> configPaths)
  {
    ArgumentNullException.ThrowIfNull(configPaths);

    foreach (string configPath in configPaths)
    {
      DevDoctorNuGetSource? devDoctorNuGetSource = FindIn(configPath);
      if (devDoctorNuGetSource is not null)
      {
        return devDoctorNuGetSource;
      }
    }

    return null;
  }

  private static DevDoctorNuGetSource? FindIn(string configPath)
  {
    if (!File.Exists(configPath))
    {
      return null;
    }

    System.Xml.Linq.XDocument xDocument;
    try
    {
      xDocument = System.Xml.Linq.XDocument.Load(configPath);
    }
    catch (System.Xml.XmlException)
    {
      return null;
    }

    System.Xml.Linq.XElement? configuration = xDocument.Root;
    System.Xml.Linq.XElement? source = configuration?
      .Element("packageSources")?
      .Elements("add")
      .FirstOrDefault(add => string.Equals(((string?)add.Attribute("value"))?.TrimEnd('/'), SourceUrl, StringComparison.OrdinalIgnoreCase));
    string? key = (string?)source?.Attribute("key");
    if (key is null)
    {
      return null;
    }

    // NuGet writes a key with spaces as an element name with _x0020_.
    string elementName = System.Xml.XmlConvert.EncodeLocalName(key);
    System.Xml.Linq.XElement? credentials = configuration?.Element("packageSourceCredentials")?.Element(elementName);
    IEnumerable<string?> credentialKeys = credentials?.Elements("add").Select(add => (string?)add.Attribute("key")) ?? [];
    bool hasUser = credentialKeys.Any(name => string.Equals(name, "Username", StringComparison.OrdinalIgnoreCase));
    bool hasPassword = credentialKeys.Any(name => name is not null && (name.Equals("Password", StringComparison.OrdinalIgnoreCase) || name.Equals("ClearTextPassword", StringComparison.OrdinalIgnoreCase)));
    return new DevDoctorNuGetSource(configPath, key, hasUser && hasPassword);
  }
}

/// <summary>The TimeWarp GitHub Packages NuGet source is configured.</summary>
/// <param name="userConfigPath">The user NuGet config to read and fix; null uses this OS's default.</param>
/// <param name="resolveCredential">Finds the token the fix stores; null uses <see cref="GitHubPackagesCredential.ResolveAsync"/>.</param>
internal sealed class GitHubPackagesSourceDoctorCheck
(
  string? userConfigPath = null,
  Func<CancellationToken, Task<GitHubPackagesCredential?>>? resolveCredential = null
) : IDevDoctorCheck
{
  private readonly string UserConfigPath = userConfigPath ?? DevDoctorNuGetConfig.UserConfigPath();
  private readonly Func<CancellationToken, Task<GitHubPackagesCredential?>> ResolveCredential = resolveCredential ?? GitHubPackagesCredential.ResolveAsync;

  public string Name => "github-packages-source";

  public string Area => DevDoctorChecks.NuGetArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    DevDoctorNuGetSource? devDoctorNuGetSource = DevDoctorNuGetConfig.Find(DevDoctorNuGetConfig.ConfigPaths(UserConfigPath, devDoctorContext.RepoRoot));
    if (devDoctorNuGetSource is { } found)
    {
      return DevDoctorCheckResult.Pass($"source {found.Key} in {found.ConfigPath}");
    }

    string detail = $"{DevDoctorNuGetConfig.SourceUrl} is not in {UserConfigPath} or the checkout's nuget.config";
    GitHubPackagesCredential? gitHubPackagesCredential = await ResolveCredential(cancellationToken).ConfigureAwait(false);
    return gitHubPackagesCredential is null
      ? DevDoctorCheckResult.Warn(detail, "gh auth login --scopes read:packages, then dev doctor --fix", DevDoctorFix.NeedsHuman)
      : DevDoctorCheckResult.Warn
        (
          detail,
          $"dotnet nuget add source {DevDoctorNuGetConfig.SourceUrl} --name {DevDoctorNuGetConfig.SourceKey} --username <user> --password <token from {gitHubPackagesCredential.Source}> --configfile \"{UserConfigPath}\"",
          DevDoctorFix.Local
        );
  }

  public async ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    GitHubPackagesCredential? gitHubPackagesCredential = await ResolveCredential(cancellationToken).ConfigureAwait(false);
    if (gitHubPackagesCredential is null)
    {
      return DevDoctorFixOutcome.Failed("no GitHub token to store with the source; run gh auth login --scopes read:packages");
    }

    if (!File.Exists(UserConfigPath))
    {
      Directory.CreateDirectory(Path.GetDirectoryName(UserConfigPath)!);
      await File.WriteAllTextAsync
      (
        UserConfigPath,
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<configuration>\n  <packageSources>\n  </packageSources>\n</configuration>\n",
        cancellationToken
      ).ConfigureAwait(false);
    }

    CommandOutput? userCommandOutput = await DevDoctorPath
      .RunAsync("gh", ["config", "get", "user", "-h", "github.com"], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    string user = userCommandOutput is { ExitCode: 0 } && userCommandOutput.Stdout.Trim().Length > 0 ? userCommandOutput.Stdout.Trim() : "git";

    List<string> arguments =
    [
      "nuget", "add", "source", DevDoctorNuGetConfig.SourceUrl,
      "--name", DevDoctorNuGetConfig.SourceKey,
      "--username", user,
      "--password", gitHubPackagesCredential.Token,
      "--configfile", UserConfigPath
    ];
    if (!OperatingSystem.IsWindows())
    {
      arguments.Add("--store-password-in-clear-text");
    }

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync("dotnet", [.. arguments], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    if (commandOutput is null)
    {
      return DevDoctorFixOutcome.Failed("could not start dotnet");
    }

    return commandOutput.ExitCode == 0
      ? DevDoctorFixOutcome.Done($"added source {DevDoctorNuGetConfig.SourceKey} with the token from {gitHubPackagesCredential.Source} to {UserConfigPath}")
      : DevDoctorFixOutcome.Failed($"dotnet nuget add source exited {commandOutput.ExitCode}: {DevDoctorPath.FirstLine(commandOutput)}");
  }
}

/// <summary>A credential for the TimeWarp GitHub Packages source exists.</summary>
/// <param name="userConfigPath">The user NuGet config to read; null uses this OS's default.</param>
internal sealed class GitHubPackagesCredentialDoctorCheck(string? userConfigPath = null) : IDevDoctorCheck
{
  private readonly string UserConfigPath = userConfigPath ?? DevDoctorNuGetConfig.UserConfigPath();

  public string Name => "github-packages-credential";

  public string Area => DevDoctorChecks.NuGetArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    DevDoctorNuGetSource? devDoctorNuGetSource = DevDoctorNuGetConfig.Find(DevDoctorNuGetConfig.ConfigPaths(UserConfigPath, devDoctorContext.RepoRoot));
    if (devDoctorNuGetSource is { HasStoredCredential: true } stored)
    {
      return DevDoctorCheckResult.Pass($"stored for source {stored.Key} in {stored.ConfigPath}");
    }

    GitHubPackagesCredential? gitHubPackagesCredential = await GitHubPackagesCredential.ResolveAsync(cancellationToken).ConfigureAwait(false);
    return gitHubPackagesCredential is not null
      ? DevDoctorCheckResult.Pass($"token from {gitHubPackagesCredential.Source} (read:packages scope not checked offline)")
      : DevDoctorCheckResult.Fail
        (
          $"no credential for GitHub Packages: no stored source credential, {GitHubPackagesCredential.GitHubTokenVariable}, {GitHubPackagesCredential.GhTokenVariable} or gh login",
          "gh auth login --scopes read:packages",
          DevDoctorFix.NeedsHuman
        );
  }
}
