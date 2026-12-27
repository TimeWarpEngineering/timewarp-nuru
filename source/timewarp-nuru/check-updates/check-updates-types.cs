#region Purpose
// Runtime types behind the generated --check-updates handler (AddCheckUpdatesRoute): the GitHub
// release DTO and the System.Text.Json source-generated context that deserializes it.
#endregion

#region Design
// The generator emits one call to UpdateChecker.CheckForUpdatesAsync. Only UpdateChecker needs
// the release parser, so the DTO and JSON context stay internal. Declaring them here also lets
// the JSON generator see the DTO, which it cannot do for generator output (#358).
// - The DTO keeps HtmlUrl as a string to match the GitHub API shape. JSON names are snake_case.
// - ParseReleases returns an empty array for a JSON null payload and throws JsonException for a
//   payload that is not a releases array.
#endregion

namespace TimeWarp.Nuru;

[SuppressMessage("Design", "CA1054:URI-like parameters should not be strings", Justification = "JSON DTO from GitHub API")]
[SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "JSON DTO from GitHub API")]
internal sealed record CheckUpdatesGitHubRelease(
  [property: JsonPropertyName("tag_name")] string TagName,
  [property: JsonPropertyName("prerelease")] bool Prerelease,
  [property: JsonPropertyName("published_at")] DateTime? PublishedAt,
  [property: JsonPropertyName("html_url")] string HtmlUrl)
{
  internal static CheckUpdatesGitHubRelease[] ParseReleases(string json) =>
    JsonSerializer.Deserialize(json, CheckUpdatesJsonSerializerContext.Default.CheckUpdatesGitHubReleaseArray) ?? [];
}

[JsonSerializable(typeof(CheckUpdatesGitHubRelease))]
[JsonSerializable(typeof(CheckUpdatesGitHubRelease[]))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
internal partial class CheckUpdatesJsonSerializerContext : JsonSerializerContext;
