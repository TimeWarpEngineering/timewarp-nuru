#region Purpose
// Entry point of the Nuru MCP server: configures stderr logging, stdio transport, and registers the tools.
#endregion

#region Design
// Logs go to stderr at every level because stdout carries the MCP protocol messages.
#endregion

HostApplicationBuilder hostApplicationBuilder = Host.CreateApplicationBuilder(args);

hostApplicationBuilder.Logging.AddConsole(consoleLoggerOptions => consoleLoggerOptions.LogToStandardErrorThreshold = LogLevel.Trace);

hostApplicationBuilder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GetExampleTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.CacheManagementTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.ValidateRouteTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GetSyntaxTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GenerateHandlerTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.ErrorHandlingTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GetVersionInfoTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GetBehaviorTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GetTypeConverterTool>()
    .WithTools<TimeWarp.Nuru.Mcp.Tools.GetEndpointTool>();

await hostApplicationBuilder.Build().RunAsync().ConfigureAwait(false);
