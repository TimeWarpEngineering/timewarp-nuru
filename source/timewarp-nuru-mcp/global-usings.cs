#region Purpose
// Global usings shared by every file in the MCP server project.
#endregion

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using ModelContextProtocol.Server;
global using System.Collections.Concurrent;
global using System.ComponentModel;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.Net.Http;
global using System.Reflection;
global using System.Runtime.CompilerServices;
global using System.Text;
global using System.Text.Json;
global using TimeWarp.Nuru;
global using TimeWarp.Nuru.Mcp.Services;

[assembly: InternalsVisibleTo("mcp-01-example-retrieval")]
[assembly: InternalsVisibleTo("mcp-02-syntax-documentation")]
[assembly: InternalsVisibleTo("mcp-03-route-validation")]
[assembly: InternalsVisibleTo("mcp-04-handler-generation")]
[assembly: InternalsVisibleTo("mcp-05-error-documentation")]
[assembly: InternalsVisibleTo("mcp-06-server-integration")]
