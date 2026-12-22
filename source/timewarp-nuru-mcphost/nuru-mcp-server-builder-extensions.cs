#region Purpose
// Extension that adds a Nuru app's routes to an MCP server registered with AddMcpServer().
#endregion

#region Design
// Public API on IMcpServerBuilder so a host that already owns an MCP server (ASP.NET Core with
// streamable HTTP) can publish a Nuru app without the stdio-only built-in mcp route. It is a runtime
// extension, not a DSL stub: the source generator does not interpret it, and the generator must ignore
// the surrounding non-Nuru builder chain (AddMcpServer, builder.Services). The app is
// passed already built; tools and instructions come from app.Capabilities, the same catalog
// --capabilities prints. The tool list is fixed when the call runs. Instructions and server info use
// ??= so a value the host set earlier wins over the app's catalog. The invoker copies the options,
// so the caller's instance is not shared.
#endregion

namespace TimeWarp.Nuru.McpHost;

public static class NuruMcpServerBuilderExtensions
{
  public static IMcpServerBuilder WithNuruTools(this IMcpServerBuilder mcpServerBuilder, NuruApp nuruApp, Action<NuruMcpHostOptions>? configure = null)
  {
    ArgumentNullException.ThrowIfNull(mcpServerBuilder);
    ArgumentNullException.ThrowIfNull(nuruApp);

    NuruMcpHostOptions nuruMcpHostOptions = new();
    configure?.Invoke(nuruMcpHostOptions);

    CapabilitiesResponse catalogCapabilitiesResponse = nuruApp.CapabilitiesResponse;
    string? instructions = NuruMcpToolCatalog.CreateInstructions(catalogCapabilitiesResponse, nuruMcpHostOptions);

    mcpServerBuilder.WithTools(NuruMcpServer.CreateTools(nuruApp, nuruMcpHostOptions));
    mcpServerBuilder.Services.Configure<McpServerOptions>(mcpServerOptions =>
    {
      mcpServerOptions.ServerInstructions ??= instructions;
      mcpServerOptions.ServerInfo ??= new Implementation { Name = catalogCapabilitiesResponse.Name, Version = catalogCapabilitiesResponse.Version };
    });

    return mcpServerBuilder;
  }
}
