#region Purpose
// Serves a Nuru app's routes as MCP tools.
#endregion

#region Design
// One tools-and-instructions source (CreateServerOptions) feeds every transport, so stdio, stream pair
// and the IMcpServerBuilder extension publish identical tools. RunStdioAsync points Console.Out at
// stderr for the whole session because stdout is the protocol stream; handler writes are captured per
// call instead of reaching either stream. The stream-pair RunAsync does not redirect the console;
// the caller owns those streams. Cancellation ends a session normally
// rather than as an error, since a host stops the server that way.
#endregion

namespace TimeWarp.Nuru.McpHost;

public static class NuruMcpServer
{
  public static IReadOnlyList<NuruMcpTool> CreateTools(NuruApp nuruApp, NuruMcpHostOptions? nuruMcpHostOptions = null)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);

    NuruMcpToolInvoker nuruMcpToolInvoker = new(nuruApp, nuruMcpHostOptions);
    return
    [
      .. NuruMcpToolCatalog.CreateTools(nuruApp.CapabilitiesResponse, nuruMcpHostOptions)
        .Select(nuruMcpToolDefinition => new NuruMcpTool(nuruMcpToolDefinition, nuruMcpToolInvoker))
    ];
  }

  public static McpServerOptions CreateServerOptions(NuruApp nuruApp, NuruMcpHostOptions? nuruMcpHostOptions = null)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);

    CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;
    McpServerOptions mcpServerOptions = new()
    {
      ServerInfo = new Implementation { Name = catalogCapabilitiesResponse.Name, Version = catalogCapabilitiesResponse.Version },
      ServerInstructions = NuruMcpToolCatalog.CreateInstructions(catalogCapabilitiesResponse, nuruMcpHostOptions),
      ToolCollection = []
    };

    foreach (NuruMcpTool nuruMcpTool in CreateTools(nuruApp, nuruMcpHostOptions))
      mcpServerOptions.ToolCollection.Add(nuruMcpTool);

    return mcpServerOptions;
  }

  public static async Task<int> RunStdioAsync(NuruApp nuruApp, NuruMcpHostOptions? nuruMcpHostOptions = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);

    McpServerOptions mcpServerOptions = CreateServerOptions(nuruApp, nuruMcpHostOptions);
    (TextWriter Out, TextWriter Error) previous = ConsoleRedirect.RedirectOutToError();
    try
    {
      StdioServerTransport stdioServerTransport = new(mcpServerOptions);
      await using (stdioServerTransport.ConfigureAwait(false))
      {
        await RunAsync(stdioServerTransport, mcpServerOptions, cancellationToken).ConfigureAwait(false);
      }
    }
    finally
    {
      ConsoleRedirect.Restore(previous);
    }

    return 0;
  }

  public static async Task RunAsync(NuruApp nuruApp, Stream inputStream, Stream outputStream, NuruMcpHostOptions? nuruMcpHostOptions = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    ArgumentNullException.ThrowIfNull(inputStream);
    ArgumentNullException.ThrowIfNull(outputStream);

    McpServerOptions mcpServerOptions = CreateServerOptions(nuruApp, nuruMcpHostOptions);
    StreamServerTransport streamServerTransport = new(inputStream, outputStream, mcpServerOptions.ServerInfo?.Name);
    await using (streamServerTransport.ConfigureAwait(false))
    {
      await RunAsync(streamServerTransport, mcpServerOptions, cancellationToken).ConfigureAwait(false);
    }
  }

  private static async Task RunAsync(ITransport transport, McpServerOptions mcpServerOptions, CancellationToken cancellationToken)
  {
    McpServer mcpServer = McpServer.Create(transport, mcpServerOptions);
    await using (mcpServer.ConfigureAwait(false))
    {
      try
      {
        await mcpServer.RunAsync(cancellationToken).ConfigureAwait(false);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
      }
    }
  }
}
