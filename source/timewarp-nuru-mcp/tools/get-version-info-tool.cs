#region Purpose
// MCP tool that reports TimeWarp.Nuru version, git commit hash, and build date from assembly metadata.
#endregion

namespace TimeWarp.Nuru.Mcp.Tools;

internal sealed class GetVersionInfoTool
{
  [McpServerTool]
  [Description("Get TimeWarp.Nuru version, git commit hash, and build information")]
  public static Task<string> GetVersionInfoAsync()
  {
    Assembly assembly = typeof(NuruApp).Assembly;

    string? informationalVersion = assembly
      .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
      .InformationalVersion;

    string? version = assembly.GetName().Version?.ToString();

    string? commitHash = assembly
      .GetCustomAttributes<AssemblyMetadataAttribute>()
      .FirstOrDefault(a => a.Key == "CommitHash")?
      .Value;

    string? commitDate = assembly
      .GetCustomAttributes<AssemblyMetadataAttribute>()
      .FirstOrDefault(a => a.Key == "CommitDate")?
      .Value;

    StringBuilder builder = new();
    builder.AppendLine("TimeWarp.Nuru Version Information");
    builder.AppendLine("==================================");
    builder.AppendLine();

    if (!string.IsNullOrEmpty(informationalVersion))
    {
      builder.Append(CultureInfo.InvariantCulture, $"Version: {informationalVersion}");
      builder.AppendLine();
    }
    else if (!string.IsNullOrEmpty(version))
    {
      builder.Append(CultureInfo.InvariantCulture, $"Version: {version}");
      builder.AppendLine();
    }
    else
    {
      builder.AppendLine("Version: Unknown");
    }

    if (!string.IsNullOrEmpty(commitHash))
    {
      builder.Append(CultureInfo.InvariantCulture, $"Commit:  {commitHash}");
      builder.AppendLine();
    }

    if (!string.IsNullOrEmpty(commitDate))
    {
      builder.Append(CultureInfo.InvariantCulture, $"Date:    {commitDate}");
      builder.AppendLine();
    }

    builder.AppendLine();
    builder.AppendLine("Assembly Information:");
    builder.Append(CultureInfo.InvariantCulture, $"  Location: {assembly.Location}");
    builder.AppendLine();
    builder.Append(CultureInfo.InvariantCulture, $"  Full Name: {assembly.FullName}");
    builder.AppendLine();

    return Task.FromResult(builder.ToString());
  }
}
