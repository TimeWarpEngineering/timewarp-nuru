#region Purpose
// Runtime types behind the generated --check-updates handler (AddCheckUpdatesRoute): the GitHub
// release DTO and the System.Text.Json source-generated context that deserializes it.
#endregion

#region Design
// These live in the library, not in generated code, because source generators cannot chain: the
// JSON generator never sees types the Nuru generator emits (#358). Generated code runs in the
// consumer's assembly and can only use public surface, so it calls the public
// CheckUpdatesGitHubRelease.ParseReleases and never names CheckUpdatesJsonSerializerContext, which
// stays internal (kanban 528: naming it caused CS0122 in every consumer).
// - The DTO keeps HtmlUrl as a string to match the GitHub API shape. JSON names are snake_case.
// - ParseReleases returns an empty array for a JSON null payload and throws JsonException for a
//   payload that is not a releases array.
#endregion

namespace TimeWarp.Nuru;

[SuppressMessage("Design", "CA1054:URI-like parameters should not be strings", Justification = "JSON DTO from GitHub API")]
[SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "JSON DTO from GitHub API")]
public sealed record CheckUpdatesGitHubRelease(
  [property: JsonPropertyName("tag_name")] string TagName,
  [property: JsonPropertyName("prerelease")] bool Prerelease,
  [property: JsonPropertyName("published_at")] DateTime? PublishedAt,
  [property: JsonPropertyName("html_url")] string HtmlUrl)
{
  [EditorBrowsable(EditorBrowsableState.Never)]
  public static CheckUpdatesGitHubRelease[] ParseReleases(string json) =>
    JsonSerializer.Deserialize(json, CheckUpdatesJsonSerializerContext.Default.CheckUpdatesGitHubReleaseArray) ?? [];
}

[JsonSerializable(typeof(CheckUpdatesGitHubRelease))]
[JsonSerializable(typeof(CheckUpdatesGitHubRelease[]))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
internal partial class CheckUpdatesJsonSerializerContext : JsonSerializerContext;
