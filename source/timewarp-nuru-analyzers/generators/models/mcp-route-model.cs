#region Purpose
// Generator model for an AddMcpRoute() call, which emits the built-in mcp route serving routes as MCP tools.
#endregion

#region Design
// - `Instructions` is app text appended to the server instructions; null means none.
// - `GroupFilter` is a dot-separated group prefix limiting the published tools; null means no limit.
// - `ContentFormat` is the underlying `NuruMcpContentFormat` value (0 text, 1 text plus JSON).
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record McpRouteModel(
  string? Instructions,
  string? GroupFilter,
  int ContentFormat);
