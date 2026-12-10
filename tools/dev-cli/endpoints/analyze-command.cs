#region Purpose
// Run Roslynator analysis and fixes on all projects.
#endregion

namespace DevCli;

[NuruRoute("analyze", Description = "Run Roslynator analysis and fixes")]
public sealed class AnalyzeCommand : ICommand<Unit>
{
  [Option("diagnostic", "d", Description = "Only fix specific diagnostic ID (e.g., RCS1036)")]
  public string? Diagnostic { get; set; }

  [Option("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }

  internal sealed class Handler : IRequestHandler<AnalyzeCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(AnalyzeCommand command, CancellationToken ct)
    {
      string? repoRoot = Git.FindRoot();

      if (repoRoot is null)
      {
        throw new InvalidOperationException("Could not find git repository root (.git not found)");
      }

      if (!File.Exists(Path.Combine(repoRoot, "timewarp-nuru.slnx")))
      {
        throw new InvalidOperationException("Could not find repository root (timewarp-nuru.slnx not found)");
      }

      Terminal.WriteLine("Running Roslynator analysis and fixes...");
      Terminal.WriteLine($"Working from: {repoRoot}");

      string slnxPath = Path.Combine(repoRoot, "timewarp-nuru.slnx");
      List<string> projects = [];

      XDocument xDocument = XDocument.Load(slnxPath);
      foreach (XElement projectXElement in xDocument.Descendants("Project"))
      {
        string? projectPath = projectXElement.Attribute("Path")?.Value;
        if (!string.IsNullOrEmpty(projectPath))
        {
          projects.Add(Path.Combine(repoRoot, projectPath));
        }
      }

      Terminal.WriteLine($"Found {projects.Count} projects to analyze");

      bool hasErrors = false;

      foreach (string project in projects)
      {
        Terminal.WriteLine($"\nAnalyzing project: {Path.GetFileName(project)}");

        List<string> roslynatorArgs = ["fix", project];

        if (!string.IsNullOrEmpty(command.Diagnostic))
        {
          roslynatorArgs.Add("--supported-diagnostics");
          roslynatorArgs.Add(command.Diagnostic);
          Terminal.WriteLine($"  Fixing diagnostic: {command.Diagnostic}");
        }

        CommandResult analyzeCommandResult = DotNet.Tool().Run("roslynator")
          .WithArguments([.. roslynatorArgs])
          .Build();

        if (command.Verbose)
        {
          Terminal.WriteLine(analyzeCommandResult.ToCommandString());
        }

        int exitCode = await analyzeCommandResult.RunAsync();

        if (exitCode == 0)
        {
          Terminal.WriteLine("  ✅ Success");
        }
        else
        {
          Terminal.WriteLine($"  ❌ Failed with exit code {exitCode}");
          hasErrors = true;
        }
      }

      if (hasErrors)
      {
        throw new InvalidOperationException("Analysis completed with errors!");
      }

      Terminal.WriteLine("\n✅ Analysis complete!");
      return Unit.Value;
    }
  }
}
