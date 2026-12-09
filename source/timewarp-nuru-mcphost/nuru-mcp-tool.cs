#region Purpose
// MCP server tool that invokes one Nuru route, created by NuruMcpServer.CreateTools.
#endregion

#region Design
// A McpServerTool subclass: the tool list is derived from the
// Nuru catalog at runtime, so there is no method to reflect over. The tool carries no logic of its own;
// every call goes to the shared invoker so all tools use one bind and render path.
#endregion

namespace TimeWarp.Nuru.McpHost;

public sealed class NuruMcpTool : McpServerTool
{
  private readonly NuruMcpToolInvoker NuruMcpToolInvoker;

  public NuruMcpTool(NuruMcpToolDefinition nuruMcpToolDefinition, NuruMcpToolInvoker nuruMcpToolInvoker)
  {
    ArgumentNullException.ThrowIfNull(nuruMcpToolDefinition);
    ArgumentNullException.ThrowIfNull(nuruMcpToolInvoker);
    NuruMcpToolDefinition = nuruMcpToolDefinition;
    NuruMcpToolInvoker = nuruMcpToolInvoker;
  }

  public NuruMcpToolDefinition NuruMcpToolDefinition { get; }

  public override Tool ProtocolTool => NuruMcpToolDefinition.Tool;

  public override IReadOnlyList<object> Metadata => [];

  public override async ValueTask<CallToolResult> InvokeAsync(
    RequestContext<CallToolRequestParams> request,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(request);
    return await NuruMcpToolInvoker.CallAsync(NuruMcpToolDefinition.EndpointCapability, request.Params?.Arguments, cancellationToken).ConfigureAwait(false);
  }
}
