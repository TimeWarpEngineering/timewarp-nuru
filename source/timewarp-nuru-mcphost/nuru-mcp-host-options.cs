#region Purpose
// Options for the MCP host, including the format a tools/call result carries.
#endregion

#region Design
// The options mirror what the built-in mcp route accepts as constants (Instructions, GroupFilter,
// ContentFormat); the rest are runtime-only and apply to the extension and RunStdioAsync paths.
// GroupFilter uses the --capabilities rule before RouteFilter narrows the MCP tool set.
// Only routes accepted by the predicate reserve tool names. A null predicate accepts every route.
// CaptureConsoleOutput defaults on because stdio hosting cannot let a handler write to stdout.
// ToolAnnotations overrides win per hint over annotations derived from the catalog, for apps that
// serve contracts they do not own. Hosts that keep an instance receive an internal copy (Clone), so
// later changes do not alter a running server.
// ToolNameSeparator joins the literal words of a route into its tool name. ExclusiveCalls applies to
// calls this process runs; a forwarded call follows the serving process's own options.
#endregion

namespace TimeWarp.Nuru.McpHost;

public enum NuruMcpContentFormat
{
  Text = 0,

  Json = 1
}

public sealed class NuruMcpHostOptions
{
  public const string DefaultToolNameSeparator = "_";

  public const string DefaultRouteToolName = "default";

  public string? Instructions { get; set; }

  public string? GroupFilter { get; set; }

  public Func<EndpointCapability, bool>? RouteFilter { get; set; }

  public NuruMcpContentFormat NuruMcpContentFormat { get; set; } = NuruMcpContentFormat.Text;

  public string ToolNameSeparator { get; set; } = DefaultToolNameSeparator;

  public bool CaptureConsoleOutput { get; set; } = true;

  public bool ExclusiveCalls { get; set; }

  public IDictionary<string, ToolAnnotations> ToolAnnotations { get; } = new Dictionary<string, ToolAnnotations>(StringComparer.Ordinal);

  internal NuruMcpHostOptions Clone()
  {
    NuruMcpHostOptions copyNuruMcpHostOptions = new()
    {
      Instructions = Instructions,
      GroupFilter = GroupFilter,
      RouteFilter = RouteFilter,
      NuruMcpContentFormat = NuruMcpContentFormat,
      ToolNameSeparator = ToolNameSeparator,
      CaptureConsoleOutput = CaptureConsoleOutput,
      ExclusiveCalls = ExclusiveCalls
    };

    foreach (KeyValuePair<string, ToolAnnotations> entryKeyValuePair in ToolAnnotations)
      copyNuruMcpHostOptions.ToolAnnotations[entryKeyValuePair.Key] = entryKeyValuePair.Value;

    return copyNuruMcpHostOptions;
  }
}
