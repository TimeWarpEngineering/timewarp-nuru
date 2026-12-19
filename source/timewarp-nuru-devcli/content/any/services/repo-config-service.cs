#region Purpose
// Reads per-repo dev-cli configuration from the file DevCliConfigLocator selects:
// .tools/timewarp/dev-cli/dev.jsonc, else the pilot .tools/devcli/dev.jsonc, else the legacy
// .timewarp/dev.jsonc (kanban tasks 630-002 and 632).
// Returns an empty RepoConfig with defaults if neither file exists.
// Uses source-generated JSON context for AOT compatibility.
// Unknown keys (e.g. a removed legacy `checkVersionStrategy`) are ignored by
// design — System.Text.Json's default deserialize behavior — so old configs
// keep parsing without a breaking error.
#endregion
#region Design
// The service owns a DevCliJsonContext instance built with the .jsonc options (case-insensitive
// names, comments skipped, trailing commas allowed); that instance's generated RepoConfig
// property is a JsonTypeInfo that carries those options. Parse deserializes through that
// JsonTypeInfo, which keeps the call on the source-generated resolver: the generic
// Deserialize<T>(string, options) overload is RequiresUnreferencedCode, which raises IL2026 and IL3050.
// options.GetTypeInfo(typeof(T)) is avoided because on net11 it trips CA2263 in consumers, and
// GetTypeInfo<T>() exists only on net11.
//
// Which file is read is DevCliConfigLocator's rule, shared with PullRequestBuildClassifier. The
// locator's conflict diagnostic (more than one candidate present and different) goes to stderr
// through the injected terminal; the selected file is still read and the others are never merged in. Read and
// parse errors of the selected file propagate unchanged, as they did for .timewarp/dev.jsonc.
// LoadAsync takes a start path so a test can point it at a scratch repository; GetConfigAsync
// starts from the current directory.
#endregion

namespace DevCli;

internal sealed class RepoConfigService : IRepoConfigService
{
  private static readonly DevCliJsonContext DevCliJsonContext = new(
    new System.Text.Json.JsonSerializerOptions
    {
      PropertyNameCaseInsensitive = true,
      ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip,
      AllowTrailingCommas = true
    });

  private readonly ITerminal Terminal;

  public RepoConfigService(ITerminal terminal)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    Terminal = terminal;
  }

  public ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default) =>
    LoadAsync(startPath: null, cancellationToken);

  public async ValueTask<RepoConfig> LoadAsync(string? startPath, CancellationToken cancellationToken = default)
  {
    DevCliConfigLocation devCliConfigLocation = DevCliConfigLocator.Locate(startPath);

    if (devCliConfigLocation.Diagnostic is not null)
    {
      Terminal.WriteErrorLine(devCliConfigLocation.Diagnostic);
    }

    if (devCliConfigLocation.ConfigPath is null)
    {
      return new RepoConfig();
    }

    string json = await File.ReadAllTextAsync(devCliConfigLocation.ConfigPath, cancellationToken).ConfigureAwait(false);

    return Parse(json);
  }

  public static RepoConfig Parse(string json)
  {
    RepoConfig? repoConfig = System.Text.Json.JsonSerializer.Deserialize(json, DevCliJsonContext.RepoConfig);

    return repoConfig ?? new RepoConfig();
  }
}
