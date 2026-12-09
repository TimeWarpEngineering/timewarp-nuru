#region Purpose
// MCP tool that explains pipeline behaviors in TimeWarp.Nuru, fetching documentation from GitHub.
#endregion

namespace TimeWarp.Nuru.Mcp.Tools;

internal sealed class GetBehaviorTool
{
  private const string DocPath = "documentation/user/features/pipeline-behaviors.md";
  private const string CacheCategory = "behaviors";

  [McpServerTool]
  [Description("Get information about TimeWarp.Nuru pipeline behaviors")]
  public static async Task<string> GetBehaviorInfoAsync(
      [Description("Force refresh from GitHub, bypassing cache")] bool forceRefresh = false)
  {
    string? content = await GitHubCacheService.FetchAsync(DocPath, CacheCategory, forceRefresh);

    if (content is null)
    {
      return "❌ **Internet access required.** Unable to fetch pipeline behaviors documentation from GitHub. " +
             "Please check your network connection and try again.";
    }

    return content;
  }
}
