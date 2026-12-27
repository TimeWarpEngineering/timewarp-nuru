#region Purpose
// Green markers: the artifact name for a key, the marker file, and picking an earlier green run.
#endregion

#region Design
// The repository-scoped endpoint supplies the base id. Missing ids cannot prove provenance.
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

  internal const string ArtifactListJq = ".artifacts[] | {id,expired,created_at,workflow_run}";

  internal static bool IsSameRepository(System.Text.Json.JsonElement artifact, out System.Text.Json.JsonElement run)
  {
    run = default;
    return artifact.ValueKind == System.Text.Json.JsonValueKind.Object
      && artifact.TryGetProperty("workflow_run", out run)
      && run.ValueKind == System.Text.Json.JsonValueKind.Object
      && run.TryGetProperty("repository_id", out System.Text.Json.JsonElement repository)
      && repository.ValueKind == System.Text.Json.JsonValueKind.Number
      && repository.TryGetInt64(out long id)
      && id > 0
      && run.TryGetProperty("head_repository_id", out System.Text.Json.JsonElement head)
      && head.ValueKind == System.Text.Json.JsonValueKind.Number
      && head.TryGetInt64(out long headId)
      && headId == id;
  }

  internal static string ArtifactName(string key)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    return GreenKeyManifest.FormatId + "-" + key.ToLowerInvariant();
  }

  internal static bool TryParseArtifactRow(string jsonLine, out GreenKeyArtifactRow greenKeyArtifactRow)
  {
    greenKeyArtifactRow = default;
    if (string.IsNullOrWhiteSpace(jsonLine))
    {
      return false;
    }

    try
    {
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(jsonLine);
      System.Text.Json.JsonElement root = jsonDocument.RootElement;
      if (!IsSameRepository(root, out System.Text.Json.JsonElement run)
        || !root.TryGetProperty("id", out System.Text.Json.JsonElement idElement)
        || idElement.ValueKind != System.Text.Json.JsonValueKind.Number
        || !idElement.TryGetInt64(out long id))
      {
        return false;
      }

      bool expired = root.TryGetProperty("expired", out System.Text.Json.JsonElement expiredElement)
        && expiredElement.ValueKind == System.Text.Json.JsonValueKind.True;
      string? createdAt = GreenKeyEvent.JsonText(root, "created_at");
      long? runId = null;
      if (run.TryGetProperty("id", out System.Text.Json.JsonElement runElement)
        && runElement.ValueKind == System.Text.Json.JsonValueKind.Number
        && runElement.TryGetInt64(out long parsedRun))
      {
        runId = parsedRun;
      }

      greenKeyArtifactRow = new GreenKeyArtifactRow(
        id,
        expired,
        createdAt,
        runId,
        GreenKeyEvent.JsonText(run, "head_sha"),
        GreenKeyEvent.JsonText(run, "head_branch"));
      return true;
    }
    catch (System.Text.Json.JsonException)
    {
      return false;
    }
  }

  internal static GreenKeyMarker? SelectMarker(string key, IEnumerable<GreenKeyArtifactRow> rows)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(rows);
    GreenKeyArtifactRow? bestGreenKeyArtifactRow = null;
    DateTimeOffset bestCreated = DateTimeOffset.MaxValue;
    foreach (GreenKeyArtifactRow greenKeyArtifactRow in rows)
    {
      if (greenKeyArtifactRow.Expired)
      {
        continue;
      }

      DateTimeOffset created = DateTimeOffset.MaxValue;
      if (greenKeyArtifactRow.CreatedAt is not null
        && DateTimeOffset.TryParse(greenKeyArtifactRow.CreatedAt, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
      {
        created = parsed;
      }

      if (bestGreenKeyArtifactRow is null || created < bestCreated || (created == bestCreated && greenKeyArtifactRow.ArtifactId < bestGreenKeyArtifactRow.Value.ArtifactId))
      {
        bestGreenKeyArtifactRow = greenKeyArtifactRow;
        bestCreated = created;
      }
    }

    if (bestGreenKeyArtifactRow is null)
    {
      return null;
    }

    GreenKeyArtifactRow chosenGreenKeyArtifactRow = bestGreenKeyArtifactRow.Value;
    return new GreenKeyMarker(key, chosenGreenKeyArtifactRow.RunId ?? 0, chosenGreenKeyArtifactRow.Commit ?? "", chosenGreenKeyArtifactRow.ArtifactId);
  }

  internal static string MarkerDocument(string key, string runId, string commit)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(runId);
    ArgumentNullException.ThrowIfNull(commit);
    using MemoryStream memoryStream = new();
    using (System.Text.Json.Utf8JsonWriter utf8JsonWriter = new(memoryStream))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteString("format", GreenKeyManifest.FormatId);
      utf8JsonWriter.WriteString("key", key);
      utf8JsonWriter.WriteString("run", runId);
      utf8JsonWriter.WriteString("commit", commit);
      utf8JsonWriter.WriteEndObject();
    }

    return System.Text.Encoding.UTF8.GetString(memoryStream.ToArray());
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
