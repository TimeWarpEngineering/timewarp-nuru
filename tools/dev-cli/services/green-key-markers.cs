#region Purpose
// Green markers: the artifact name for a key, the marker file, and picking an earlier green run.
#endregion

#region Design
// Markers are GitHub Actions artifacts named green-key-v1-&lt;key&gt;. Artifacts are repo-scoped, so a master
// push can see a pull request marker. The Actions cache is branch-scoped and would miss that case.
// A run step does not receive ACTIONS_RUNTIME_TOKEN, so dev workflow does not call the artifact service.
// After a same-repo full success it writes artifacts/green-key/marker.json and appends
// green_key_artifact=&lt;name&gt; to GITHUB_OUTPUT. The workflow upload step publishes that file.
// Fork pull requests must not stage a marker. A path-filter skip did not run tests, so it does not stage.
// The artifact list jq projection uses the short branch name for head_branch (master, not
// refs/heads/master), and carry probes keep master rows. Picking an earlier green run takes the
// earliest non-expired artifact, or null when none remain. The marker file is gitignored under
// artifacts/ and the step output is set only when a marker is staged.
#endregion

namespace DevCli;

internal static class GreenKeyMarkers
{
  internal const string MarkerRelativePath = "artifacts/green-key/marker.json";

  internal const string ArtifactOutputName = "green_key_artifact";

  internal const string ArtifactListJq =
    ".artifacts[] | {id,expired,created_at,run_id:.workflow_run.id,head_sha:.workflow_run.head_sha,head_branch:.workflow_run.head_branch}";

  internal static string ArtifactName(string key)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    return GreenKeyManifest.FormatId + "-" + key.ToLowerInvariant();
  }

  internal static bool TryParseArtifactRow(string jsonLine, out GreenKeyArtifactRow row)
  {
    row = default;
    if (string.IsNullOrWhiteSpace(jsonLine))
    {
      return false;
    }

    try
    {
      using JsonDocument document = JsonDocument.Parse(jsonLine);
      JsonElement root = document.RootElement;
      if (!root.TryGetProperty("id", out JsonElement idElement) || !idElement.TryGetInt64(out long id))
      {
        return false;
      }

      bool expired = root.TryGetProperty("expired", out JsonElement expiredElement)
        && expiredElement.ValueKind == JsonValueKind.True;
      string? createdAt = GreenKeyEvent.JsonText(root, "created_at");
      long? runId = null;
      if (root.TryGetProperty("run_id", out JsonElement runElement)
        && runElement.ValueKind == JsonValueKind.Number
        && runElement.TryGetInt64(out long parsedRun))
      {
        runId = parsedRun;
      }

      row = new GreenKeyArtifactRow(
        id,
        expired,
        createdAt,
        runId,
        GreenKeyEvent.JsonText(root, "head_sha"),
        GreenKeyEvent.JsonText(root, "head_branch"));
      return true;
    }
    catch (JsonException)
    {
      return false;
    }
  }

  internal static GreenKeyMarker? SelectMarker(string key, IEnumerable<GreenKeyArtifactRow> rows)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(rows);
    GreenKeyArtifactRow? best = null;
    DateTimeOffset bestCreated = DateTimeOffset.MaxValue;
    foreach (GreenKeyArtifactRow row in rows)
    {
      if (row.Expired)
      {
        continue;
      }

      DateTimeOffset created = DateTimeOffset.MaxValue;
      if (row.CreatedAt is not null
        && DateTimeOffset.TryParse(row.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
      {
        created = parsed;
      }

      if (best is null || created < bestCreated || (created == bestCreated && row.ArtifactId < best.Value.ArtifactId))
      {
        best = row;
        bestCreated = created;
      }
    }

    if (best is null)
    {
      return null;
    }

    GreenKeyArtifactRow chosen = best.Value;
    return new GreenKeyMarker(key, chosen.RunId ?? 0, chosen.Commit ?? "", chosen.ArtifactId);
  }

  internal static string MarkerDocument(string key, string runId, string commit)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    using MemoryStream stream = new();
    using (Utf8JsonWriter writer = new(stream))
    {
      writer.WriteStartObject();
      writer.WriteString("format", GreenKeyManifest.FormatId);
      writer.WriteString("key", key);
      writer.WriteString("run", runId);
      writer.WriteString("commit", commit);
      writer.WriteEndObject();
    }

    return Encoding.UTF8.GetString(stream.ToArray());
  }

  internal static string ArtifactOutputLine(string key)
  {
    ArgumentNullException.ThrowIfNull(key);
    return ArtifactOutputName + "=" + ArtifactName(key);
  }
}

internal sealed record GreenKeyMarker(string Key, long RunId, string Commit, long ArtifactId);

internal readonly record struct GreenKeyArtifactRow(
  long ArtifactId,
  bool Expired,
  string? CreatedAt,
  long? RunId,
  string? Commit,
  string? HeadBranch = null);
