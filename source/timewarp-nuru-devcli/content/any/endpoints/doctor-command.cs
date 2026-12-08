#region Purpose
// `dev doctor`: can this machine and this checkout build, test and release this repo?
// (kanban task 611). Reports each requirement with a remedy; --fix applies the safe ones.
#endregion
#region Design
// The route lives here, in DevCli, so no repo defines `doctor` itself. The common checks ship
// with DevCli; a repo adds its own through DevDoctorChecks.AddRepoChecks (dev-doctor-checks.cs).
// DevDoctorRunner does the work. Exit code 1 when any check fails or --only/--skip names an
// unknown area; warnings exit 0.
//
// doctor versus audit: `dev audit` checks the repo's tracked content and its fixes are commits.
// `dev doctor` checks the machine and the checkout, and its fixes never change a tracked file.
// `ganda doctor` covers the agent, harness and ganda config side; this does not repeat it.
// Never call `dev audit`, `ganda repo audit` or `ganda doctor` from here.
//
// The default run makes no network call. It also runs as the runfile on a fresh clone
// (`dotnet run tools/dev-cli/dev.cs doctor`), where ./bin/dev does not exist yet; the repo root
// falls back to the current directory outside a git work tree so the git check can say so.
#endregion

namespace DevCli;

/// <summary>
/// Check whether this machine and checkout can build, test and release this repo.
/// </summary>
[NuruRoute("doctor", Description = "Check this machine and checkout can build, test and release this repo (--fix applies safe local fixes)")]
internal sealed class DoctorCommand : ICommand<Unit>
{
  [Option("fix", Description = "Apply local, reversible fixes (never sudo or a login) and check again")]
  public bool Fix { get; set; }

  [Option("json", Description = "Print one machine-readable report and no table")]
  public bool Json { get; set; }

  [Option("only", Description = "Comma-separated areas or check names to run (dotnet, dev-cli, nuget, tools, or a repo's own)")]
  public string? Only { get; set; }

  [Option("skip", Description = "Comma-separated areas or check names to leave out")]
  public string? Skip { get; set; }

  internal sealed class Handler : IRequestHandler<DoctorCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(DoctorCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);

      DevDoctorContext devDoctorContext = new(Git.FindRoot() ?? Environment.CurrentDirectory);
      DevDoctorOptions devDoctorOptions = new
      (
        command.Fix,
        command.Json,
        DevDoctorOptions.SplitList(command.Only),
        DevDoctorOptions.SplitList(command.Skip)
      );
      DevDoctorReport devDoctorReport = await DevDoctorRunner
        .RunAsync(DevDoctorChecks.All(), devDoctorContext, devDoctorOptions, Terminal, cancellationToken)
        .ConfigureAwait(false);

      if (devDoctorReport.ExitCode != 0)
      {
        Environment.ExitCode = devDoctorReport.ExitCode;
      }

      return Unit.Value;
    }
  }
}
