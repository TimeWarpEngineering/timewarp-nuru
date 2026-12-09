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
  public static IReadOnlyList<NuruMcpTool> CreateTools(NuruApp app, NuruMcpHostOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(app);

    NuruMcpToolInvoker invoker = new(app, options);
    return
    [
      .. NuruMcpToolCatalog.CreateTools(app.Capabilities, options)
        .Select(definition => new NuruMcpTool(definition, invoker))
    ];
  }

  public static McpServerOptions CreateServerOptions(NuruApp app, NuruMcpHostOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(app);

    CapabilitiesResponse catalog = app.Capabilities;
    McpServerOptions serverOptions = new()
    {
      ServerInfo = new Implementation { Name = catalog.Name, Version = catalog.Version },
      ServerInstructions = NuruMcpToolCatalog.CreateInstructions(catalog, options),
      ToolCollection = []
    };

    foreach (NuruMcpTool tool in CreateTools(app, options))
      serverOptions.ToolCollection.Add(tool);

    return serverOptions;
  }

  public static async Task<int> RunStdioAsync(NuruApp app, NuruMcpHostOptions? options = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(app);

    McpServerOptions serverOptions = CreateServerOptions(app, options);
    (TextWriter Out, TextWriter Error) previous = ConsoleRedirect.RedirectOutToError();
    try
    {
      StdioServerTransport transport = new(serverOptions);
      await using (transport.ConfigureAwait(false))
      {
        await RunAsync(transport, serverOptions, cancellationToken).ConfigureAwait(false);
      }
    }
    finally
    {
      ConsoleRedirect.Restore(previous);
    }

    return 0;
  }

  public static async Task RunAsync(NuruApp app, Stream input, Stream output, NuruMcpHostOptions? options = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(app);
    ArgumentNullException.ThrowIfNull(input);
    ArgumentNullException.ThrowIfNull(output);

    McpServerOptions serverOptions = CreateServerOptions(app, options);
    StreamServerTransport transport = new(input, output, serverOptions.ServerInfo?.Name);
    await using (transport.ConfigureAwait(false))
    {
      await RunAsync(transport, serverOptions, cancellationToken).ConfigureAwait(false);
    }
  }

  private static async Task RunAsync(ITransport transport, McpServerOptions serverOptions, CancellationToken cancellationToken)
  {
    McpServer server = McpServer.Create(transport, serverOptions);
    await using (server.ConfigureAwait(false))
    {
      try
      {
        await server.RunAsync(cancellationToken).ConfigureAwait(false);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
      }
    }
  }
}
