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
      .FirstOrDefault(assemblyMetadataAttribute => assemblyMetadataAttribute.Key == "CommitHash")?
      .Value;

    string? commitDate = assembly
      .GetCustomAttributes<AssemblyMetadataAttribute>()
      .FirstOrDefault(assemblyMetadataAttribute => assemblyMetadataAttribute.Key == "CommitDate")?
      .Value;

    StringBuilder stringBuilder = new();
    stringBuilder.AppendLine("TimeWarp.Nuru Version Information");
    stringBuilder.AppendLine("==================================");
    stringBuilder.AppendLine();

    if (!string.IsNullOrEmpty(informationalVersion))
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"Version: {informationalVersion}");
      stringBuilder.AppendLine();
    }
    else if (!string.IsNullOrEmpty(version))
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"Version: {version}");
      stringBuilder.AppendLine();
    }
    else
    {
      stringBuilder.AppendLine("Version: Unknown");
    }

    if (!string.IsNullOrEmpty(commitHash))
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"Commit:  {commitHash}");
      stringBuilder.AppendLine();
    }

    if (!string.IsNullOrEmpty(commitDate))
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"Date:    {commitDate}");
      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("Assembly Information:");
    stringBuilder.Append(CultureInfo.InvariantCulture, $"  Location: {assembly.Location}");
    stringBuilder.AppendLine();
    stringBuilder.Append(CultureInfo.InvariantCulture, $"  Full Name: {assembly.FullName}");
    stringBuilder.AppendLine();

    return Task.FromResult(stringBuilder.ToString());
  }
}
