#region Purpose
// The `dev doctor` checks of area nuget: the TimeWarp GitHub Packages NuGet
// source is configured, and a credential for it exists.
#endregion
#region Design
// Both checks apply when checkVersionConfig.feeds resolves to include GitHub Packages
// or the checkout lists the TimeWarp source in nuget.config. A user source alone
// does not opt a checkout in. Report not applicable before looking for credentials.
//
// Both read files and local credential stores only; neither calls the feed, so the default run
// makes no network call. That also means a token's read:packages scope is not checked here.
//
// Source: looked up on the effective source list. The user NuGet config (%APPDATA%\NuGet\
// NuGet.Config on Windows, ~/.nuget/NuGet/NuGet.Config elsewhere) is applied first and the
// checkout's own nuget.config after it, the way NuGet merges them: a later add replaces its key,
// and a <clear /> drops every source listed before it. So when the checkout's nuget.config
// clears, a source in the user config is not used. That case warns NeedsHuman: the only fix is
// an edit to the tracked nuget.config, which --fix never makes, and --fix writes nothing. A missing source warns.
// The fix is Local only when GitHubPackagesCredential finds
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
// Credential: a packageSourceCredentials entry for the effective source's key in any of those
// configs (NuGet merges credentials across them) passes;
// otherwise GitHubPackagesCredential (GITHUB_TOKEN, GH_TOKEN, `gh auth token`), the same lookup
// `dev check-version` and `dev release` use against that feed. A missing credential fails
// only for a checkout that declares the feed. The remedy is an interactive gh login (NeedsHuman).
//
// A packageSourceCredentials key with spaces is written by NuGet as an element name with
// _x0020_ in place of each space, so the credential lookup must match that form.
#endregion

namespace DevCli;

internal readonly record struct DevDoctorNuGetSource(string ConfigPath, string Key, bool HasStoredCredential);

internal readonly record struct DevDoctorNuGetResolution(DevDoctorNuGetSource? DevDoctorNuGetSource, string? ClearedBy);

internal static class DevDoctorNuGetConfig
{
  public const string SourceUrl = "https://nuget.pkg.github.com/TimeWarpEngineering/index.json";

  public const string SourceKey = "TimeWarpEngineering";

  public static string UserConfigPath() =>
    OperatingSystem.IsWindows()
      ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NuGet", "NuGet.Config")
      : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "NuGet", "NuGet.Config");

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

  public static DevDoctorCheckResult NotApplicableDevDoctorCheckResult =>
    DevDoctorCheckResult.Pass("not applicable: this checkout does not declare GitHub Packages");

  public static DevDoctorNuGetResolution? ResolveIfDeclared(string userConfigPath, string repoRoot)
  {
    IReadOnlyList<string> paths = ConfigPaths(userConfigPath, repoRoot);
    if (Find([.. paths.Skip(1)]) is null)
    {
      string? configPath = DevCliConfigLocator.LocateInRoot(repoRoot).ConfigPath;
      RepoConfig? repoConfig = configPath is null ? null : RepoConfigService.Parse(File.ReadAllText(configPath));
      PackageFeeds packageFeeds = PackageFeedsResolver.Resolve(repoConfig?.CheckVersionConfig?.Feeds).ResolvedPackageFeeds;
      if (!packageFeeds.HasFlag(PackageFeeds.GitHubPackages))
      {
        return null;
      }
    }

    return Resolve(paths);
  }

  public static DevDoctorNuGetSource? Find(IReadOnlyList<string> configPaths) => Resolve(configPaths).DevDoctorNuGetSource;

  public static DevDoctorNuGetResolution Resolve(IReadOnlyList<string> configPaths)
  {
    ArgumentNullException.ThrowIfNull(configPaths);

    List<(string ConfigPath, string Key, string Url)> sources = [];
    List<System.Xml.Linq.XElement> configurations = [];
    string? clearedBy = null;
    foreach (string configPath in configPaths)
    {
      System.Xml.Linq.XElement? configurationXElement = Load(configPath);
      if (configurationXElement is null)
      {
        continue;
      }

      configurations.Add(configurationXElement);
      foreach (System.Xml.Linq.XElement packageSourceXElement in configurationXElement.Element("packageSources")?.Elements() ?? [])
      {
        if (packageSourceXElement.Name.LocalName == "clear")
        {
          sources.Clear();
          clearedBy = configPath;
        }
        else if (packageSourceXElement.Name.LocalName == "add" && (string?)packageSourceXElement.Attribute("key") is { } key)
        {
          sources.RemoveAll(source => string.Equals(source.Key, key, StringComparison.OrdinalIgnoreCase));
          sources.Add((configPath, key, (string?)packageSourceXElement.Attribute("value") ?? string.Empty));
        }
      }
    }

    (string ConfigPath, string Key, string Url) found = sources
      .FirstOrDefault(source => string.Equals(source.Url.TrimEnd('/'), SourceUrl, StringComparison.OrdinalIgnoreCase));
    if (found.Key is null)
    {
      return new DevDoctorNuGetResolution(null, clearedBy);
    }

    string elementName = System.Xml.XmlConvert.EncodeLocalName(found.Key);
    bool hasStoredCredential = configurations.Any(configurationXElement => HasCredential(configurationXElement.Element("packageSourceCredentials")?.Element(elementName)));
    return new DevDoctorNuGetResolution(new DevDoctorNuGetSource(found.ConfigPath, found.Key, hasStoredCredential), clearedBy);
  }

  private static System.Xml.Linq.XElement? Load(string configPath)
  {
    if (!File.Exists(configPath))
    {
      return null;
    }

    try
    {
      return System.Xml.Linq.XDocument.Load(configPath).Root;
    }
    catch (System.Xml.XmlException)
    {
      return null;
    }
  }

  private static bool HasCredential(System.Xml.Linq.XElement? credentialsXElement)
  {
    IEnumerable<string?> credentialKeys = credentialsXElement?.Elements("add").Select(addXElement => (string?)addXElement.Attribute("key")) ?? [];
    bool hasUser = credentialKeys.Any(name => string.Equals(name, "Username", StringComparison.OrdinalIgnoreCase));
    bool hasPassword = credentialKeys.Any(name => name is not null && (name.Equals("Password", StringComparison.OrdinalIgnoreCase) || name.Equals("ClearTextPassword", StringComparison.OrdinalIgnoreCase)));
    return hasUser && hasPassword;
  }
}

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

    if (DevDoctorNuGetConfig.ResolveIfDeclared(UserConfigPath, devDoctorContext.RepoRoot) is not { } devDoctorNuGetResolution)
    {
      return DevDoctorNuGetConfig.NotApplicableDevDoctorCheckResult;
    }

    if (devDoctorNuGetResolution.DevDoctorNuGetSource is { } foundDevDoctorNuGetSource)
    {
      return DevDoctorCheckResult.Pass($"source {foundDevDoctorNuGetSource.Key} in {foundDevDoctorNuGetSource.ConfigPath}");
    }

    if (CheckoutClearedBy(devDoctorNuGetResolution) is { } clearingConfigPath)
    {
      return DevDoctorCheckResult.Warn
      (
        $"{DevDoctorNuGetConfig.SourceUrl} is not on the effective source list: {clearingConfigPath} clears package sources, so the user config's sources are not used",
        $"add <add key=\"{DevDoctorNuGetConfig.SourceKey}\" value=\"{DevDoctorNuGetConfig.SourceUrl}\" /> after <clear /> in {clearingConfigPath} if this checkout needs the feed; --fix does not edit the tracked nuget.config",
        DevDoctorFix.NeedsHuman
      );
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

    if (DevDoctorNuGetConfig.ResolveIfDeclared(UserConfigPath, devDoctorContext.RepoRoot) is not { } devDoctorNuGetResolution)
    {
      return DevDoctorFixOutcome.NoFixDevDoctorFixOutcome;
    }

    if (devDoctorNuGetResolution.DevDoctorNuGetSource is null && CheckoutClearedBy(devDoctorNuGetResolution) is { } clearingConfigPath)
    {
      return DevDoctorFixOutcome.Failed($"{clearingConfigPath} clears package sources, so a source in {UserConfigPath} would not be used; the user config was not changed");
    }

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

  private string? CheckoutClearedBy(DevDoctorNuGetResolution devDoctorNuGetResolution) =>
    devDoctorNuGetResolution.ClearedBy is { } clearedBy && !string.Equals(Path.GetFullPath(clearedBy), Path.GetFullPath(UserConfigPath), StringComparison.Ordinal)
      ? clearedBy
      : null;
}

internal sealed class GitHubPackagesCredentialDoctorCheck(string? userConfigPath = null) : IDevDoctorCheck
{
  private readonly string UserConfigPath = userConfigPath ?? DevDoctorNuGetConfig.UserConfigPath();

  public string Name => "github-packages-credential";

  public string Area => DevDoctorChecks.NuGetArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    if (DevDoctorNuGetConfig.ResolveIfDeclared(UserConfigPath, devDoctorContext.RepoRoot) is not { } devDoctorNuGetResolution)
    {
      return DevDoctorNuGetConfig.NotApplicableDevDoctorCheckResult;
    }

    if (devDoctorNuGetResolution.DevDoctorNuGetSource is { HasStoredCredential: true } storedDevDoctorNuGetSource)
    {
      return DevDoctorCheckResult.Pass($"stored for source {storedDevDoctorNuGetSource.Key} in {storedDevDoctorNuGetSource.ConfigPath}");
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
