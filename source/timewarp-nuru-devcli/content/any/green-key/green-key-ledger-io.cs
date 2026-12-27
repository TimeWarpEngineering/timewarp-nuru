#region Purpose
// Green-key IO: marker lookup and staging, the runner image, and the committed tree the ledger hashes.
#endregion

#region Design
// The artifact's workflow_run omits the event. A PR can also have a branch named master.
// Split from green-key-ledger.cs so each file stays within the line limit. Lookup uses gh api.
// A run step has no ACTIONS_RUNTIME_TOKEN, so Stage writes a file and a GITHUB_OUTPUT name
// for the workflow upload step. It does not call the artifact service.
// Stage: no outputs means the ci job does not upload a marker. The step summary is only a copy;
// the terminal lines are the record.
#endregion

namespace DevCli;

internal static partial class GreenKeyLedger
{
  private static async Task<GreenKeyLookup> FindAsync(
    string repository,
    string repoRoot,
    string key,
    CancellationToken cancellationToken)
  {
    if (!GreenKeyManifest.IsKey(key))
    {
      return new GreenKeyLookup(null, LookupStatus.Unavailable, []);
    }

    string name = GreenKeyMarkers.ArtifactName(key);
    string path = "repos/" + repository + "/actions/artifacts?per_page=100&name=" + Uri.EscapeDataString(name);
    CommandOutput? listedCommandOutput;
    try
    {
      listedCommandOutput = await Gh.Api(path)
        .WithPaginate()
        .WithJq(GreenKeyMarkers.ArtifactListJq)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
    }
    catch (System.ComponentModel.Win32Exception)
    {
      listedCommandOutput = null;
    }

    if (listedCommandOutput?.NotFound != false)
    {
      return new GreenKeyLookup(null, LookupStatus.Unavailable, []);
    }

    if (listedCommandOutput.ExitCode != 0)
    {
      return new GreenKeyLookup(null, LookupStatus.Failed, []);
    }

    List<GreenKeyArtifactRow> rows = [];
    string text = (listedCommandOutput.Stdout ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    foreach (string line in text.Split('\n'))
    {
      if (GreenKeyMarkers.TryParseArtifactRow(line, out GreenKeyArtifactRow greenKeyArtifactRow))
      {
        rows.Add(greenKeyArtifactRow);
      }
    }

    return new GreenKeyLookup(GreenKeyMarkers.SelectMarker(key, rows), LookupStatus.Ok, rows);
  }

  private static async Task<PackageProbe> ProbePackagesAsync(
    string repository,
    string repoRoot,
    long runId,
    CancellationToken cancellationToken)
  {
    string path = "repos/" + repository + "/actions/runs/" + runId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    try
    {
      CommandOutput runCommandOutput = await Gh.Api(path)
        .WithJq(".event")
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      if (runCommandOutput.ExitCode != 0)
      {
        return PackageProbe.Unknown;
      }

      if (GreenKeySkip.CheckRunEvent(runCommandOutput.Stdout) is PackageProbe packageProbe)
      {
        return packageProbe;
      }

      CommandOutput artifactsCommandOutput = await Gh.Api(path + "/artifacts?per_page=100")
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      return artifactsCommandOutput.ExitCode == 0 && !string.IsNullOrWhiteSpace(artifactsCommandOutput.Stdout)
        ? GreenKeySkip.CheckPackages(artifactsCommandOutput.Stdout, runId)
        : PackageProbe.Unknown;
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return PackageProbe.Unknown;
    }
  }

  private static GreenKeyStageResult Stage(string repoRoot, string key, string runId, string commit)
  {
    if (!GreenKeyManifest.IsKey(key))
    {
      return new GreenKeyStageResult(false, "reason=bad-key");
    }

    string? outputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
    if (string.IsNullOrWhiteSpace(outputPath))
    {
      return new GreenKeyStageResult(false, "reason=no-github-output");
    }

    string relative = GreenKeyMarkers.MarkerRelativePath;
    string full = Path.Combine(repoRoot, relative.Replace('/', Path.DirectorySeparatorChar));
    try
    {
      string? directory = Path.GetDirectoryName(full);
      if (string.IsNullOrEmpty(directory))
      {
        return new GreenKeyStageResult(false, "reason=marker-file");
      }

      Directory.CreateDirectory(directory);
      File.WriteAllText(full, GreenKeyMarkers.MarkerDocument(key, runId, commit));
      File.AppendAllText(outputPath, GreenKeyMarkers.ArtifactOutputLine(key) + "\n");
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return new GreenKeyStageResult(false, "reason=marker-file error=" + GreenKeyLog.Redact(exception.Message));
    }

    return new GreenKeyStageResult(true, "artifact=" + GreenKeyMarkers.ArtifactName(key) + " path=" + relative);
  }

  private static async Task WriteOutputsAsync(
    string key,
    bool writer,
    LookupResult lookupResult,
    string runKind,
    long? carryRun,
    CancellationToken cancellationToken)
  {
    string? outputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
    if (string.IsNullOrEmpty(outputPath))
    {
      return;
    }

    string carry = carryRun is long id ? id.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
    string text = "green_key=" + key + "\n"
      + "green_key_writer=" + (writer ? "true" : "false") + "\n"
      + "green_key_earlier=" + GreenKeyLog.LookupResultName(lookupResult) + "\n"
      + "green_key_run=" + runKind + "\n"
      + "green_key_carry_run=" + carry + "\n";
    try
    {
      await File.AppendAllTextAsync(outputPath, text, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
    }
  }

  private static string? ReadEventJson()
  {
    string? eventPath = Environment.GetEnvironmentVariable("GITHUB_EVENT_PATH");
    if (string.IsNullOrWhiteSpace(eventPath) || !File.Exists(eventPath))
    {
      return null;
    }

    try
    {
      return File.ReadAllText(eventPath);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return null;
    }
  }

  private static async Task<string> HeadShaAsync(string repoRoot, CancellationToken cancellationToken)
  {
    try
    {
      CommandOutput headCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-parse", "HEAD")
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      return headCommandOutput.ExitCode == 0 ? headCommandOutput.Stdout.Trim() : "";
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return "";
    }
  }

  private static async Task<string> SdkVersionAsync(CancellationToken cancellationToken)
  {
    try
    {
      CommandOutput versionCommandOutput = await DotNet.WithVersion()
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      if (versionCommandOutput.ExitCode == 0 && !string.IsNullOrWhiteSpace(versionCommandOutput.Stdout))
      {
        return versionCommandOutput.Stdout.Trim();
      }
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return "unknown";
    }

    return "unknown";
  }

  private static async Task<string> RunnerImageAsync(CancellationToken cancellationToken)
  {
    string? imageOs = Environment.GetEnvironmentVariable("ImageOS");
    string? imageVersion = Environment.GetEnvironmentVariable("ImageVersion");
    string? dpkgHash = await DpkgStatusHashAsync(cancellationToken).ConfigureAwait(false);
    return GreenKeyRunnerImage.Describe(imageOs, imageVersion, dpkgHash);
  }

  private static async Task<string?> DpkgStatusHashAsync(CancellationToken cancellationToken)
  {
    const string Path = "/var/lib/dpkg/status";
    if (!File.Exists(Path))
    {
      return null;
    }

    await using FileStream fileStream = File.OpenRead(Path);
    byte[] hash = await System.Security.Cryptography.SHA256.HashDataAsync(fileStream, cancellationToken).ConfigureAwait(false);
    return Convert.ToHexStringLower(hash);
  }

  private static List<string> ReadImagePulls(string repoRoot)
  {
    HashSet<string> tags = [];
    CollectImagePulls(Path.Combine(repoRoot, ".github", "workflows", "workflow.yml"), tags);
    CollectImageTree(Path.Combine(repoRoot, ".github", "scripts"), tags);
    CollectImageTree(Path.Combine(repoRoot, ".github", "actions"), tags);
    List<string> sorted = [.. tags];
    sorted.Sort(StringComparer.Ordinal);
    return sorted;
  }

  private static void CollectImageTree(string directory, HashSet<string> tags)
  {
    if (!Directory.Exists(directory))
    {
      return;
    }

    foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
      .OrderBy(path => path, StringComparer.Ordinal))
    {
      CollectImagePulls(file, tags);
    }
  }

  private static void CollectImagePulls(string path, HashSet<string> tags)
  {
    if (!File.Exists(path))
    {
      return;
    }

    foreach (string tag in GreenKeyRunnerImage.FindImagePulls(File.ReadAllText(path)))
    {
      tags.Add(tag);
    }
  }

  private static async Task<Dictionary<string, string?>> ResolveDigestsAsync(
    IReadOnlyList<string> tags,
    CancellationToken cancellationToken)
  {
    Dictionary<string, string?> digests = [];
    foreach (string tag in tags)
    {
      digests[tag] = await ResolveDigestAsync(tag, cancellationToken).ConfigureAwait(false);
    }

    return digests;
  }

  private static async Task<string?> ResolveDigestAsync(string tag, CancellationToken cancellationToken)
  {
    try
    {
      CommandOutput inspectedCommandOutput = await Shell.Builder("docker")
        .WithArguments("buildx", "imagetools", "inspect", "--format", "{{.Manifest.Digest}}", tag)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      if (inspectedCommandOutput.ExitCode == 0)
      {
        string digest = inspectedCommandOutput.Stdout.Trim();
        if (digest.StartsWith("sha256:", StringComparison.Ordinal))
        {
          return digest;
        }
      }
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }

    return null;
  }

  private static void AppendSummary(string markdown)
  {
    string? path = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
    if (string.IsNullOrWhiteSpace(path))
    {
      return;
    }

    try
    {
      File.AppendAllText(path, markdown);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
    }
  }

  private enum ForceRead
  {
    NotSet,
    FullRun,
    Unreadable
  }
}
