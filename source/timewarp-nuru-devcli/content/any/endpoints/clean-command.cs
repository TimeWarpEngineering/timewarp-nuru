#region Purpose
// Clean the solution and all build artifacts
#endregion
#region Design
// Uses IRepoCleanService from TimeWarp.Amuru for comprehensive cleaning.
// Executes dotnet restore, dotnet clean, then removes bin/obj directories.
#endregion

namespace DevCli;

/// <summary>
/// Clean solution and build artifacts.
/// </summary>
[NuruRoute("clean", Description = "Clean solution and build artifacts")]
internal sealed class CleanCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<CleanCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly IRepoCleanService RepoCleanService;

    public Handler(ITerminal terminal, IRepoCleanService repoCleanService)
    {
      Terminal = terminal;
      RepoCleanService = repoCleanService;
    }

    public async ValueTask<Unit> Handle(CleanCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);

      Terminal.WriteLine("Cleaning repository...");

      CleanResult cleanResult = await RepoCleanService
        .CleanAsync(cancellationToken)
        .ConfigureAwait(false);

      Terminal.WriteLine
      (
        $"Deleted {cleanResult.ObjDirectoriesDeleted} obj directories, {cleanResult.BinDirectoriesDeleted} bin directories"
          .Green()
      );

      if (cleanResult.RootBinFilesCleaned > 0)
      {
        Terminal.WriteLine
        (
          $"Cleaned {cleanResult.RootBinFilesCleaned} files from root bin/ (preserved dev executable)"
            .Green()
        );
      }

      Terminal.WriteLine("\nClean completed successfully!".Green());
      return Unit.Value;
    }
  }
}
