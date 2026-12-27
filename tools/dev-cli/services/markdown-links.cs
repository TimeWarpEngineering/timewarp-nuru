#region Purpose
// Check local links alongside the samples so a moved example fails CI.
#endregion

#region Design
// Match inline Markdown links and images. Only check the path, leaving URLs
// and heading fragments to the renderer. Historical task notes and agent
// workspace files are outside the published documentation.
#endregion

namespace DevCli;

internal static partial class MarkdownLinks
{
  [GeneratedRegex(@"\]\(([^\s)#?]+)")]
  private static partial Regex InlinePath();

  internal static async Task VerifyAsync(string repoRoot, CancellationToken cancellationToken)
  {
    CommandOutput commandOutput = await Shell.Builder("git")
      .WithArguments("ls-files", "-z", "*.md", ":!kanban/**", ":!.agent/workspace/**")
      .WithWorkingDirectory(repoRoot)
      .CaptureAsync(cancellationToken);

    List<string> broken = [];
    foreach (string file in commandOutput.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries))
    {
      string source = Path.Combine(repoRoot, file);
      if (!File.Exists(source))
        continue;

      string directory = Path.GetDirectoryName(source)!;
      foreach (Match match in InlinePath().Matches(await File.ReadAllTextAsync(source, cancellationToken)))
      {
        string target = match.Groups[1].Value;
        if (target.Contains(':') || target.StartsWith("//", StringComparison.Ordinal))
          continue;

        if (!Path.Exists(Path.Combine(directory, Uri.UnescapeDataString(target))))
          broken.Add($"{file} -> {target}");
      }
    }

    if (broken.Count > 0)
      throw new InvalidOperationException($"Broken Markdown links:{Environment.NewLine}{string.Join(Environment.NewLine, broken)}");
  }
}
