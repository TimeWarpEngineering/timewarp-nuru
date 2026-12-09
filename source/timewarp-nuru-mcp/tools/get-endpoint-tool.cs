#region Purpose
// MCP tool that explains endpoints in TimeWarp.Nuru, fetching documentation from GitHub.
#endregion

namespace TimeWarp.Nuru.Mcp.Tools;

internal sealed class GetEndpointTool
{
  private const string DocPath = "documentation/user/features/endpoints.md";
  private const string CacheCategory = "endpoints";

  [McpServerTool]
  [Description("Get information about TimeWarp.Nuru endpoints ([NuruRoute])")]
  public static async Task<string> GetEndpointInfoAsync(
      [Description("Force refresh from GitHub, bypassing cache")] bool forceRefresh = false)
  {
    string? content = await GitHubCacheService.FetchAsync(DocPath, CacheCategory, forceRefresh);

    if (content is null)
    {
      return "❌ **Internet access required.** Unable to fetch endpoints documentation from GitHub. " +
             "Please check your network connection and try again.";
    }

    return content;
  }
}
