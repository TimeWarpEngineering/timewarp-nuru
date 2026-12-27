#region Purpose
// Opt-in Release build of the repository solution.
#endregion
#region Design
// Let the SDK select the solution at the Git root. Cleaning is a separate route.
#endregion

namespace DevCli;

[NuruRoute("build", Description = "Build the repository solution in Release")]
internal sealed class BuildCommand : ICommand<Unit>
{
  [Option("verbose", "v", Description = "Show full build output")]
  public bool Verbose { get; set; }

  internal CommandResult CreateBuild(string repoRoot) =>
    DotNet.Build()
      .WithConfiguration("Release")
      .WithVerbosity(Verbose ? Verbosity.Normal : Verbosity.Minimal)
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .Build();

  internal sealed class Handler(ITerminal terminal) : IRequestHandler<BuildCommand, Unit>
  {
    public async ValueTask<Unit> Handle(BuildCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      string? root = Git.FindRoot();
      if (root is null)
      {
        terminal.WriteErrorLine("dev build: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      CommandResult commandResult = command.CreateBuild(root);
      if (command.Verbose)
      {
        terminal.WriteLine(commandResult.ToCommandString());
      }

      int exitCode = await commandResult.RunAsync(cancellationToken).ConfigureAwait(false);
      if (exitCode != 0)
      {
        Environment.ExitCode = exitCode;
      }

      return Unit.Value;
    }
  }
}
